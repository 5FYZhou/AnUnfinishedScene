using Numerics = System.Numerics;
using UnityEngine;
using Unfinished.Data;
using Unfinished.Logic;
using Unfinished.Logic.CameraMotion;
using Unfinished.Presentation.Root;

namespace Unfinished.Presentation
{
    public class CameraController : MonoBehaviour, ISceneRoot, IRenderTicked
    {
        public int Order => SceneOrder.Camera;

        private GameRoot _root;
        private CameraLogic _logic;

        private void OnEnable() => GameRoot.Instance.RegisterSceneRoot(this);

        private void OnDisable()
        {
            GameRoot.Instance.UnregisterSceneRoot(this);
            _logic = null;
        }

        public void Attach()
        {
            _root = GameRoot.Instance;

            CameraFlightConfig config = CameraFlightDefaults.Create()
                .WithBackstage(ToPose(mainCam.transform))
                .WithDuration(flyTime);

            if (screenViewPoint != null)
                config = config.WithFrontstage(ToPose(screenViewPoint));
            if (flyCurve != null)
                config = config.WithCurve(SampleCurve(flyCurve));

            _logic = new CameraLogic(in config, _root.GameManager);
            ApplyCameraSwitch(false);
        }

        public void RenderTick(float deltaTime, in InputSnapshot input)
        {
            if (_logic == null) return;
            CameraFrame frame = _logic.Tick(deltaTime, in input);
            if (frame.HasPose) ApplyPose(in frame.Pose);
            if (frame.SwitchCamera) ApplyCameraSwitch(frame.UseScreenCamera);
        }

        private void ApplyPose(in CameraPose pose)
        {
            Numerics.Vector3 p = pose.Position;
            Numerics.Quaternion r = pose.Rotation;
            mainCam.transform.position = new Vector3(p.X, p.Y, p.Z);
            mainCam.transform.rotation = new Quaternion(r.X, r.Y, r.Z, r.W);
        }

        private void ApplyCameraSwitch(bool useScreenCamera)
        {
            if (useScreenCamera)
            {
                mainCam.enabled = false;
                screenCam.targetTexture = null;
                screenCam.enabled = true;
            }
            else
            {
                screenCam.enabled = false;
                screenCam.targetTexture = screenRT;
                mainCam.enabled = true;
            }
        }

        private static CameraPose ToPose(Transform tf) =>
            new CameraPose(
                new Numerics.Vector3(tf.position.x, tf.position.y, tf.position.z),
                new Numerics.Quaternion(tf.rotation.x, tf.rotation.y, tf.rotation.z, tf.rotation.w));

        private static float[] SampleCurve(AnimationCurve curve)
        {
            const int count = 101;
            float[] samples = new float[count];
            for (int i = 0; i < count; i++)
            {
                samples[i] = curve.Evaluate((float)i / (count - 1));
            }
            return samples;
        }

        public Camera mainCam;
        public Camera screenCam;
        public RenderTexture screenRT;
        public Transform screenViewPoint;
        public float flyTime = 0.6f;
        public AnimationCurve flyCurve;
    }
}
