using Unfinished.Data;

namespace Unfinished.Logic.CameraMotion
{
    public interface ICameraView
    {
        void SetPose(in CameraPose pose);
        void UseScreenCamera(bool useScreenCamera);
    }
}
