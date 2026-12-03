namespace QuestX.Camera
{
    /// <summary>
    /// Pinhole intrinsics for one camera resolution, in pixels. The app builds these from Meta's
    /// <c>PassthroughCameraAccess.CameraIntrinsics</c> (see <c>MetaCameraIntrinsics</c>); desktop
    /// checks and replays construct them directly.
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
