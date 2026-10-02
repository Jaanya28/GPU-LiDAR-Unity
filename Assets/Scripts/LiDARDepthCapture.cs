using UnityEngine;
using UnityEngine.Experimental.Rendering;

public class LiDARDepthCapture : MonoBehaviour
{
    [Header("Depth Capture")]
    [SerializeField] private int textureResolution = 256;
    [SerializeField] private float nearClip = 0.1f;
    [SerializeField] private float farClip = 100f;

    private Camera[] faceCameras;
    private RenderTexture[] faceTextures;

    public RenderTexture PositiveX => faceTextures[0];
    public RenderTexture NegativeX => faceTextures[1];
    public RenderTexture PositiveY => faceTextures[2];
    public RenderTexture NegativeY => faceTextures[3];
    public RenderTexture PositiveZ => faceTextures[4];
    public RenderTexture NegativeZ => faceTextures[5];

    private readonly Vector3[] faceDirections =
    {
        Vector3.right,
        Vector3.left,
        Vector3.up,
        Vector3.down,
        Vector3.forward,
        Vector3.back
    };

    private void Start()
    {
        CreateFaceCameras();
        CreateFaceTextures();
        CaptureScene();
    }

    private void CreateFaceCameras()
    {
        faceCameras = new Camera[6];

        for (int i = 0; i < 6; i++)
        {
            GameObject cameraObject =
                new GameObject(
                    "LiDAR_DepthCamera_" + i
                );

            cameraObject.transform.SetParent(transform);

            cameraObject.transform.localPosition =
                Vector3.zero;

            cameraObject.transform.rotation =
                Quaternion.LookRotation(
                    faceDirections[i],
                    GetUpDirection(i)
                );

            Camera cam =
                cameraObject.AddComponent<Camera>();

            cam.enabled = false;

            cam.fieldOfView = 90f;
            cam.aspect = 1f;

            cam.nearClipPlane = nearClip;
            cam.farClipPlane = farClip;

            cam.clearFlags =
                CameraClearFlags.SolidColor;

            cam.backgroundColor =
                Color.black;

            faceCameras[i] = cam;
        }
    }

    private Vector3 GetUpDirection(int face)
    {
        switch (face)
        {
            case 0:
                return Vector3.up;

            case 1:
                return Vector3.up;

            case 2:
                return Vector3.forward;

            case 3:
                return Vector3.back;

            case 4:
                return Vector3.up;

            case 5:
                return Vector3.up;

            default:
                return Vector3.up;
        }
    }

    private void CreateFaceTextures()
    {
        faceTextures = new RenderTexture[6];

        for (int i = 0; i < 6; i++)
        {
            RenderTexture texture =
                new RenderTexture(
                    textureResolution,
                    textureResolution,
                    24,
                    RenderTextureFormat.ARGBFloat
                );

            texture.name =
                "LiDAR_Depth_Face_" + i;

            texture.useMipMap = false;
            texture.autoGenerateMips = false;

            texture.depthStencilFormat =
                GraphicsFormat.D32_SFloat;

            texture.Create();

            faceTextures[i] = texture;

            Debug.Log(
                "LiDAR face " +
                i +
                " depth format: " +
                texture.depthStencilFormat
            );
        }

        Debug.Log(
            "LiDAR GPU depth textures created: " +
            textureResolution +
            " x " +
            textureResolution
        );
    }

    private void CaptureScene()
    {
        if (faceCameras == null ||
            faceTextures == null)
        {
            Debug.LogError(
                "LiDARDepthCapture: " +
                "Depth capture not initialized."
            );

            return;
        }

        for (int i = 0; i < 6; i++)
        {
            faceCameras[i].transform.position =
                transform.position;

            faceCameras[i].targetTexture =
                faceTextures[i];

            faceCameras[i].Render();

            faceCameras[i].targetTexture =
                null;
        }

        Debug.Log(
            "LiDAR GPU six-face depth capture successful."
        );
    }

    private void OnDestroy()
    {
        if (faceCameras != null)
        {
            for (int i = 0; i < faceCameras.Length; i++)
            {
                if (faceCameras[i] != null)
                {
                    Destroy(
                        faceCameras[i].gameObject
                    );
                }
            }

            faceCameras = null;
        }

        if (faceTextures != null)
        {
            for (int i = 0; i < faceTextures.Length; i++)
            {
                if (faceTextures[i] != null)
                {
                    faceTextures[i].Release();
                }
            }

            faceTextures = null;
        }
    }
}