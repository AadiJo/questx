using System;

namespace QuestX.Camera
{
    /// <summary>
    /// Converts sensor-space pinhole intrinsics into the pixel space of a captured image.
    /// </summary>
    public static class ImageIntrinsics
    {
        /// <summary>
        /// Scales <paramref name="sensor"/>, whose size is the full sensor resolution, to an image
        /// of <paramref name="imageWidth"/> by <paramref name="imageHeight"/> pixels the way the
        /// camera produces it: a centered crop of the sensor to the image's aspect ratio, then a
        /// uniform scale (as in Meta's <c>PassthroughCameraAccess.CalcSensorCropRegion</c>).
        /// </summary>
        /// <returns>False if a size or focal length is not positive, or a value is not finite.</returns>
        public static bool TryFromSensor(
            CameraIntrinsics sensor,
            int imageWidth,
            int imageHeight,
            out CameraIntrinsics image
        )
        {
            image = default;
            if (
                sensor.Width <= 0
                || sensor.Height <= 0
                || imageWidth <= 0
                || imageHeight <= 0
                || !(sensor.FocalLengthX > 0 && double.IsFinite(sensor.FocalLengthX))
                || !(sensor.FocalLengthY > 0 && double.IsFinite(sensor.FocalLengthY))
                || !double.IsFinite(sensor.PrincipalPointX)
                || !double.IsFinite(sensor.PrincipalPointY)
            )
            {
                return false;
            }

            double scaleX = (double)imageWidth / sensor.Width;
            double scaleY = (double)imageHeight / sensor.Height;
            double maxScale = Math.Max(scaleX, scaleY);
            double cropWidth = sensor.Width * (scaleX / maxScale);
            double cropHeight = sensor.Height * (scaleY / maxScale);
            double cropX = (sensor.Width - cropWidth) * 0.5;
            double cropY = (sensor.Height - cropHeight) * 0.5;
            double pixelsPerSensorX = imageWidth / cropWidth;
            double pixelsPerSensorY = imageHeight / cropHeight;

            image = new CameraIntrinsics(
                sensor.FocalLengthX * pixelsPerSensorX,
                sensor.FocalLengthY * pixelsPerSensorY,
                (sensor.PrincipalPointX - cropX) * pixelsPerSensorX,
                (sensor.PrincipalPointY - cropY) * pixelsPerSensorY,
                imageWidth,
                imageHeight
            );
            return true;
        }
    }
}
