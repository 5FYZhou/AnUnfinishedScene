using System.Collections;
using UnityEngine;
using UnityEngine.Device;
using Unfinished.Logic;
using Unfinished.Presentation.Root;

namespace Unfinished.Presentation
{
public class CameraController : MonoBehaviour, ISceneRoot, IRenderTicked
{
    public int Order => SceneOrder.Camera;

    private void OnEnable() => GameRoot.Instance.RegisterSceneRoot(this);
    private void OnDisable() => GameRoot.Instance.UnregisterSceneRoot(this);

    public void Attach() { }

    public Camera mainCam;
    public Camera screenCam;

    public RenderTexture screenRT;

    public Transform screenViewPoint;

    public float flyTime = 0.6f;
    public AnimationCurve flyCurve;

    bool inScreenView = false;
    bool isSwitching = false;

    Vector3 mainStartPos;
    Quaternion mainStartRot;

    void Start()
    {
        // 初始状态
        mainCam.enabled = true;
        screenCam.enabled = false;
    }

    public void RenderTick(float deltaTime)
    {
        if (!isSwitching && TabPressed())
        {
            if (!inScreenView)
                StartCoroutine(FlyIntoScreen());
            else
                StartCoroutine(FlyBack());
        }
    }

    bool TabPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return UnityEngine.InputSystem.Keyboard.current != null
            && UnityEngine.InputSystem.Keyboard.current.tabKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.Tab);
#endif
    }

    IEnumerator FlyIntoScreen()
    {
        isSwitching = true;

        // 记录主相机初始状态
        mainStartPos = mainCam.transform.position;
        mainStartRot = mainCam.transform.rotation;

        float t = 0f;

        while (t < flyTime)
        {
            t += Time.deltaTime;
            float k = flyCurve.Evaluate(t / flyTime);

            mainCam.transform.position =
                Vector3.Lerp(mainStartPos, screenViewPoint.position, k);

            mainCam.transform.rotation =
                Quaternion.Slerp(mainStartRot, screenViewPoint.rotation, k);

            yield return null;
        }
        // 飞行结束
        mainCam.transform.position = screenViewPoint.position;
        mainCam.transform.rotation = screenViewPoint.rotation;
        // 切到 Screen Camera
        mainCam.enabled = false;
        screenCam.targetTexture = null;
        screenCam.enabled = true;

        inScreenView = true;
        isSwitching = false;

        //触发切换摄像机事件
        EventCenter.CallChangeCamera(inScreenView);
    }

    IEnumerator FlyBack()
    {
        isSwitching = true;

        // 切回 Main Camera
        screenCam.enabled = false;
        screenCam.targetTexture = screenRT;
        mainCam.enabled = true;

        float t = 0f;

        Vector3 startPos = mainCam.transform.position;
        Quaternion startRot = mainCam.transform.rotation;

        while (t < flyTime)
        {
            t += Time.deltaTime;
            float k = flyCurve.Evaluate(t / flyTime);

            mainCam.transform.position =
                Vector3.Lerp(startPos, mainStartPos, k);

            mainCam.transform.rotation =
                Quaternion.Slerp(startRot, mainStartRot, k);

            yield return null;
        }

        inScreenView = false;
        isSwitching = false;

        //触发切换摄像机事件
        EventCenter.CallChangeCamera(inScreenView);
    }
}
}
