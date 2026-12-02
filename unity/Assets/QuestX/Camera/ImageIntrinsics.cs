using System;
using Meta.XR;
using UnityEngine;

namespace QuestX.Camera
{
    /// <summary>
    /// Converts sensor-space pinhole intrinsics into the pixel space of a captured image.
    /// </summary>
    public static class ImageIntrinsics
    {
        /// <summary>
        /// Scales <paramref name="sensor"/> to an image of <paramref name="imageResolution"/> the
        /// way the camera produces it: a centered crop of the sensor to the image's aspect ratio,
        /// then a uniform scale (as in <c>PassthroughCameraAccess.CalcSensorCropRegion</c>).
        /// <see cref="PassthroughCameraAccess.CameraIntrinsics.SensorResolution"/> and the lens
        /// pose are kept.
        /// </summary>
        /// <returns>False if a resolution or focal length is not positive, or a value is not
        /// finite.</returns>
        public static bool TryFromSensor(
            PassthroughCameraAccess.CameraIntrinsics sensor,
            Vector2Int imageResolution,
            out PassthroughCameraAccess.CameraIntrinsics image
        )
        {
            image = sensor;
            Vector2Int sensorResolution = sensor.SensorResolution;
            if (
                sensorResolution.x <= 0
                || sensorResolution.y <= 0
                || imageResolution.x <= 0
                || imageResolution.y <= 0
                || !(sensor.FocalLength.x > 0 && float.IsFinite(sensor.FocalLength.x))
                || !(sensor.FocalLength.y > 0 && float.IsFinite(sensor.FocalLength.y))
                || !float.IsFinite(sensor.PrincipalPoint.x)
                || !float.IsFinite(sensor.PrincipalPoint.y)
            )
            {
                return false;
            }

            double scaleX = (double)imageResolution.x / sensorResolution.x;
            double scaleY = (double)imageResolution.y / sensorResolution.y;
            double maxScale = Math.Max(scaleX, scaleY);
            double cropWidth = sensorResolution.x * (scaleX / maxScale);
            double cropHeight = sensorResolution.y * (scaleY / maxScale);
            double cropX = (sensorResolution.x - cropWidth) * 0.5;
            double cropY = (sensorResolution.y - cropHeight) * 0.5;
            double pixelsPerSensorX = imageResolution.x / cropWidth;
            double pixelsPerSensorY = imageResolution.y / cropHeight;

            image.FocalLength = new Vector2(
                (float)(sensor.FocalLength.x * pixelsPerSensorX),
                (float)(sensor.FocalLength.y * pixelsPerSensorY)
            );
            image.PrincipalPoint = new Vector2(
                (float)((sensor.PrincipalPoint.x - cropX) * pixelsPerSensorX),
                (float)((sensor.PrincipalPoint.y - cropY) * pixelsPerSensorY)
            );
            return true;
        }
    }
}
