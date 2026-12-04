namespace QuestX.Camera
{
    /// <summary>
    /// Pinhole intrinsics for one image size, in pixels. The cameras report calibration for the
    /// full sensor; <see cref="ImageIntrinsics.TryFromSensor"/> converts it to the captured image
    /// the solver and covariance code work in. Desktop checks and replays construct these directly.
    /// </summary>
    public readonly struct CameraIntrinsics
    {
        public double FocalLengthX { get; }
        public double FocalLengthY { get; }
        public double PrincipalPointX { get; }
        public double PrincipalPointY { get; }

        /// <summary>Image size these intrinsics describe.</summary>
        public int Width { get; }
        public int Height { get; }

        public CameraIntrinsics(
            double focalLengthX,
            double focalLengthY,
            double principalPointX,
            double principalPointY,
            int width,
            int height
        )
        {
            FocalLengthX = focalLengthX;
            FocalLengthY = focalLengthY;
            PrincipalPointX = principalPointX;
            PrincipalPointY = principalPointY;
            Width = width;
            Height = height;
        }
    }
}
