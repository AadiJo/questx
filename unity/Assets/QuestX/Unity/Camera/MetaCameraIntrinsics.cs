using Meta.XR;

namespace QuestX.Camera
{
    /// <summary>
    /// Maps Meta's passthrough intrinsics to the portable <see cref="CameraIntrinsics"/> that the
    /// solver and covariance code use. Applied wherever intrinsics leave the camera APIs.
    /// </summary>
    public static class MetaCameraIntrinsics
    {
        public static CameraIntrinsics ToPortable(
            this PassthroughCameraAccess.CameraIntrinsics intrinsics
        ) =>
            new CameraIntrinsics(
                intrinsics.FocalLength.x,
                intrinsics.FocalLength.y,
                intrinsics.PrincipalPoint.x,
                intrinsics.PrincipalPoint.y,
                intrinsics.SensorResolution.x,
                intrinsics.SensorResolution.y
            );
    }
}
