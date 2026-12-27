namespace Unfinished.Data
{
    public readonly struct Vec3
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;

        public Vec3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
    }

    public readonly struct Quat
    {
        public readonly float X;
        public readonly float Y;
        public readonly float Z;
        public readonly float W;

        public Quat(float x, float y, float z, float w)
        {
            X = x;
            Y = y;
            Z = z;
            W = w;
        }
    }

    public readonly struct CameraPose
    {
        public readonly Vec3 Position;
        public readonly Quat Rotation;

        public CameraPose(Vec3 position, Quat rotation)
        {
            Position = position;
            Rotation = rotation;
        }
    }

    public readonly struct CameraFrame
    {
        public readonly bool HasPose;
        public readonly CameraPose Pose;
        public readonly bool SwitchCamera;
        public readonly bool UseScreenCamera;

        public CameraFrame(bool hasPose, in CameraPose pose,
            bool switchCamera, bool useScreenCamera)
        {
            HasPose = hasPose;
            Pose = pose;
            SwitchCamera = switchCamera;
            UseScreenCamera = useScreenCamera;
        }
    }

    public readonly struct CameraFlightConfig
    {
        public readonly CameraPose Backstage;
        public readonly CameraPose Frontstage;
        public readonly float Duration;
        public readonly float[] CurveSamples;

        public CameraFlightConfig(CameraPose backstage, CameraPose frontstage,
            float duration, float[] curveSamples)
        {
            Backstage = backstage;
            Frontstage = frontstage;
            Duration = duration;
            CurveSamples = curveSamples;
        }

        public float Evaluate(float t)
        {
            float[] samples = CurveSamples;
            if (samples == null || samples.Length == 0) return t;
            if (samples.Length == 1) return samples[0];

            float clamped = t < 0f ? 0f : (t > 1f ? 1f : t);
            float scaled = clamped * (samples.Length - 1);
            int i = (int)scaled;
            if (i >= samples.Length - 1) return samples[samples.Length - 1];

            float frac = scaled - i;
            return samples[i] + (samples[i + 1] - samples[i]) * frac;
        }

        public CameraFlightConfig WithBackstage(CameraPose pose) =>
            new CameraFlightConfig(pose, Frontstage, Duration, CurveSamples);

        public CameraFlightConfig WithFrontstage(CameraPose pose) =>
            new CameraFlightConfig(Backstage, pose, Duration, CurveSamples);

        public CameraFlightConfig WithDuration(float duration) =>
            new CameraFlightConfig(Backstage, Frontstage, duration, CurveSamples);

        public CameraFlightConfig WithCurve(float[] samples) =>
            new CameraFlightConfig(Backstage, Frontstage, Duration, samples);
    }

    public static class CameraFlightDefaults
    {
        private const int SampleCount = 101;

        public static CameraFlightConfig Create() =>
            new CameraFlightConfig(
                new CameraPose(
                    new Vec3(-6.79f, 5.13f, -0.71f),
                    new Quat(0.019683845f, 0.4162193f, -0.011506772f, 0.9089784f)),
                new CameraPose(
                    new Vec3(-2.17f, 5.05f, 6.55f),
                    new Quat(0f, 1f, 0f, 0f)),
                0.6f,
                CreateLinearCurve());

        private static float[] CreateLinearCurve()
        {
            float[] samples = new float[SampleCount];
            for (int i = 0; i < SampleCount; i++)
            {
                samples[i] = (float)i / (SampleCount - 1);
            }
            return samples;
        }
    }
}
