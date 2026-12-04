using Meta.XR;

namespace QuestX.Camera
{
    /// <summary>
    /// Maps Meta's passthrough intrinsics to the portable <see cref="CameraIntrinsics"/> that the
    /// solver and covariance code use. Applied wherever intrinsics leave Meta's camera API.
    /// </summary>
    public static class MetaCameraIntrinsics
    {
        /// <summary>
        /// Meta reports calibration for the full sensor, whatever resolution it captures at. This
        /// converts it to the pixel space of an <paramref name="imageWidth"/> by
        /// <paramref name="imageHeight"/> capture, where tag corners are measured.
        /// </summary>
        /// <returns>False if the calibration is unusable (see
        /// <see cref="ImageIntrinsics.TryFromSensor"/>).</returns>
        public static bool TryToImage(
            this PassthroughCameraAccess.CameraIntrinsics sensor,
            int imageWidth,
            int imageHeight,
            out CameraIntrinsics image
        ) =>
            ImageIntrinsics.TryFromSensor(
                new CameraIntrinsics(
                    sensor.FocalLength.x,
                    sensor.FocalLength.y,
                    sensor.PrincipalPoint.x,
                    sensor.PrincipalPoint.y,
                    sensor.SensorResolution.x,
                    sensor.SensorResolution.y
                ),
                imageWidth,
                imageHeight,
                out image
            );
    }
}
