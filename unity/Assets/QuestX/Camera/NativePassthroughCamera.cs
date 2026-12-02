using System;
using System.Text;
using Meta.XR;
using QuestX.Native.Camera;
using UnityEngine;

namespace QuestX.Camera
{
    /// <summary>
    /// The passthrough camera through our own NDK Camera2 client (<c>libquestxcamera.so</c>)
    /// instead of Meta's <see cref="PassthroughCameraAccess"/>. Frames arrive as luma on the
    /// camera's own thread, so a detector thread can start on each frame as soon as it exists,
    /// with no GPU readback and no wait for the next Unity frame. Only one instance may run, and
    /// <see cref="PassthroughCameraAccess"/> must not hold the same camera meanwhile: Camera2
    /// gives a camera to one client at a time.
    /// </summary>
    public sealed unsafe class NativePassthroughCamera : IDisposable
    {
        /// <summary>Fixed auto-exposure frame rates the Quest 3 cameras accept.</summary>
        private static readonly int[] SupportedFps = { 15, 30, 60 };

        private bool running;

        public string CameraId { get; }
        public Vector2Int Resolution { get; }
        public int Fps { get; }

        /// <summary>
        /// Intrinsics for <see cref="Resolution"/> and the lens pose, in the same conventions as
        /// <see cref="PassthroughCameraAccess.Intrinsics"/>.
        /// </summary>
        public PassthroughCameraAccess.CameraIntrinsics Intrinsics { get; }

        private NativePassthroughCamera(
            string cameraId,
            Vector2Int resolution,
            int fps,
            PassthroughCameraAccess.CameraIntrinsics intrinsics
        )
        {
            CameraId = cameraId;
            Resolution = resolution;
            Fps = fps;
            Intrinsics = intrinsics;
        }

        /// <summary>
        /// Opens the camera at <paramref name="position"/> and starts streaming. Throws
        /// <see cref="InvalidOperationException"/> with the native status if it cannot.
        /// </summary>
        public static NativePassthroughCamera Start(
            PassthroughCameraAccess.CameraPositionType position,
            Vector2Int resolution,
            int requestedFps
        )
        {
            var idBytes = new byte[64];
            QxCameraInfo info;
            int found;
            fixed (byte* id = idBytes)
            {
                found = QuestXCameraNatives.qx_camera_find(
                    position == PassthroughCameraAccess.CameraPositionType.Left ? 0 : 1,
                    id,
                    idBytes.Length,
                    &info
                );
            }
            if (found != 0)
            {
                throw new InvalidOperationException(
                    $"No {position} passthrough camera found (status {found})"
                );
            }
            int length = Array.IndexOf(idBytes, (byte)0);
            string cameraId = Encoding.ASCII.GetString(idBytes, 0, length < 0 ? 0 : length);

            int fps = SupportedFps[SupportedFps.Length - 1];
            foreach (int candidate in SupportedFps)
            {
                if (candidate >= requestedFps)
                {
                    fps = candidate;
                    break;
                }
            }

            var intrinsics = ComputeIntrinsics(info, resolution);
            int started;
            fixed (byte* id = idBytes)
            {
                started = QuestXCameraNatives.qx_camera_start(id, resolution.x, resolution.y, fps);
            }
            if (started != 0)
            {
                throw new InvalidOperationException(
                    $"Camera {cameraId} failed to start at {resolution.x}x{resolution.y} {fps} fps (status {started})"
                );
            }
            return new NativePassthroughCamera(cameraId, resolution, fps, intrinsics)
            {
                running = true,
            };
        }

        /// <summary>
        /// Scales the active-array calibration to the output resolution. The lens pose uses MRUK's
        /// conversion from Camera2's to Unity's axes.
        /// </summary>
        private static PassthroughCameraAccess.CameraIntrinsics ComputeIntrinsics(
            QxCameraInfo info,
            Vector2Int resolution
        )
        {
            var t = new Vector3(
                info.pose_translation[0],
                info.pose_translation[1],
                info.pose_translation[2]
            );
            var r = info.pose_rotation;
            var sensor = new PassthroughCameraAccess.CameraIntrinsics
            {
                FocalLength = new Vector2(info.intrinsics[0], info.intrinsics[1]),
                PrincipalPoint = new Vector2(info.intrinsics[2], info.intrinsics[3]),
                SensorResolution = new Vector2Int(
                    info.active_width > 0 ? info.active_width : resolution.x,
                    info.active_height > 0 ? info.active_height : resolution.y
                ),
                LensOffset = new Pose(
                    new Vector3(t.x, t.y, -t.z),
                    Quaternion.Inverse(new Quaternion(-r[0], -r[1], r[2], r[3]))
                        * Quaternion.Euler(180, 0, 0)
                ),
            };
            if (!ImageIntrinsics.TryFromSensor(sensor, resolution, out var image))
            {
                throw new InvalidOperationException(
                    $"Camera reported unusable intrinsics for {resolution.x}x{resolution.y}"
                );
            }
            return image;
        }

        /// <summary>
        /// Waits for a frame newer than the last one. Returns 1 with a frame, 0 on timeout, or a
        /// negative native status when the camera stopped or failed. The frame's pixels stay
        /// valid until <see cref="Release"/> or the next call.
        /// </summary>
        public int Acquire(int timeoutMs, out QxFrame frame)
        {
            QxFrame result = default;
            int status = running ? QuestXCameraNatives.qx_camera_acquire(&result, timeoutMs) : -1;
            frame = status > 0 ? result : default;
            return status;
        }

        public void Release()
        {
            if (running)
                QuestXCameraNatives.qx_camera_release();
        }

        public QxCameraStats Stats
        {
            get
            {
                QxCameraStats stats;
                QuestXCameraNatives.qx_camera_get_stats(&stats);
                return stats;
            }
        }

        public void Dispose()
        {
            if (!running)
                return;
            running = false;
            QuestXCameraNatives.qx_camera_stop();
        }
    }
}
