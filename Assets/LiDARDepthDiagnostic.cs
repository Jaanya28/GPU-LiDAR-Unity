using System.Collections;
using UnityEngine;

public class LiDARDepthDiagnostic : MonoBehaviour
{
    private IEnumerator Start()
    {
        // Wait until LiDARDepthCapture has created
        // and rendered all six depth textures.
        yield return null;
        yield return null;

        LiDARDepthCapture capture =
            GetComponent<LiDARDepthCapture>();

        if (capture == null)
        {
            Debug.LogError(
                "LiDARDepthDiagnostic: " +
                "LiDARDepthCapture not found."
            );

            yield break;
        }

        RenderTexture depthTexture =
            capture.PositiveZ;

        if (depthTexture == null)
        {
            Debug.LogError(
                "LiDARDepthDiagnostic: " +
                "Positive Z texture is null."
            );

            yield break;
        }

        RenderTexture previous =
            RenderTexture.active;

        RenderTexture.active =
            depthTexture;

        Texture2D readTexture =
            new Texture2D(
                depthTexture.width,
                depthTexture.height,
                TextureFormat.RGBAFloat,
                false
            );

        readTexture.ReadPixels(
            new Rect(
                0,
                0,
                depthTexture.width,
                depthTexture.height
            ),
            0,
            0
        );

        readTexture.Apply();

        Color centerPixel =
            readTexture.GetPixel(
                depthTexture.width / 2,
                depthTexture.height / 2
            );

        RenderTexture.active =
            previous;

        Destroy(readTexture);

        Debug.Log(
            "LiDAR Positive Z CENTER PIXEL R = " +
            centerPixel.r
        );

        Debug.Log(
            "Expected R for 4.5 m = " +
            (4.5f / 100f)
        );

        Debug.Log(
            "Positive Z center interpreted range = " +
            (centerPixel.r * 100f) +
            " m"
        );
    }
}