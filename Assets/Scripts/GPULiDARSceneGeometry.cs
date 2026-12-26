
using System;
using System.Collections.Generic;
using UnityEngine;

public class GPULiDARSceneGeometry : MonoBehaviour
{
    [Serializable]
    public struct GPUTriangle
    {
        public Vector3 v0;
        public Vector3 v1;
        public Vector3 v2;

        public GPUTriangle(Vector3 v0, Vector3 v1, Vector3 v2)
        {
            this.v0 = v0;
            this.v1 = v1;
            this.v2 = v2;
        }
    }

    [Header("Scene Geometry")]
    [SerializeField]
    private bool includeInactiveObjects = false;

    [SerializeField]
    private bool includeTriggerColliders = false;

    [SerializeField]
    private bool rebuildOnStart = true;

    private ComputeBuffer triangleBuffer;

    private readonly List<GPUTriangle> triangles =
        new List<GPUTriangle>();

    public ComputeBuffer TriangleBuffer => triangleBuffer;

    public int TriangleCount => triangles.Count;

    private const int TriangleStride = sizeof(float) * 9;

    private void Start()
    {
        if (rebuildOnStart)
        {
            BuildSceneGeometry();
        }
    }

    public void BuildSceneGeometry()
    {
        ReleaseBuffer();
        triangles.Clear();

        MeshFilter[] meshFilters =
            FindObjectsByType<MeshFilter>(
                includeInactiveObjects
                    ? FindObjectsInactive.Include
                    : FindObjectsInactive.Exclude,
                FindObjectsSortMode.None
            );

        foreach (MeshFilter meshFilter in meshFilters)
        {
            if (meshFilter == null)
                continue;

            if (meshFilter.sharedMesh == null)
                continue;

            // Exclude the LiDAR sensor and the entire vehicle.
            if (IsPartOfThisObject(meshFilter.transform))
                continue;

            MeshRenderer meshRenderer =
                meshFilter.GetComponent<MeshRenderer>();

            if (meshRenderer == null)
                continue;

            if (!includeInactiveObjects &&
                !meshRenderer.gameObject.activeInHierarchy)
            {
                continue;
            }

            if (!meshRenderer.enabled)
                continue;

            AddMeshTriangles(meshFilter);
        }

        if (triangles.Count == 0)
        {
            Debug.LogWarning(
                "GPULiDARSceneGeometry: No scene triangles were found."
            );

            return;
        }

        triangleBuffer = new ComputeBuffer(
            triangles.Count,
            TriangleStride,
            ComputeBufferType.Structured
        );

        triangleBuffer.SetData(triangles);

        Debug.Log(
            "GPU LiDAR scene geometry built: " +
            triangles.Count +
            " triangles."
        );
    }

    private void AddMeshTriangles(MeshFilter meshFilter)
    {
        Mesh mesh = meshFilter.sharedMesh;

        Vector3[] vertices = mesh.vertices;
        int[] indices = mesh.triangles;

        Matrix4x4 localToWorld =
            meshFilter.transform.localToWorldMatrix;

        for (int i = 0; i < indices.Length; i += 3)
        {
            Vector3 v0 = localToWorld.MultiplyPoint3x4(
                vertices[indices[i]]
            );

            Vector3 v1 = localToWorld.MultiplyPoint3x4(
                vertices[indices[i + 1]]
            );

            Vector3 v2 = localToWorld.MultiplyPoint3x4(
                vertices[indices[i + 2]]
            );

            triangles.Add(
                new GPUTriangle(v0, v1, v2)
            );
        }
    }

    private bool IsPartOfThisObject(Transform candidate)
    {
        // Exclude the sensor object and its children.
        if (candidate == transform ||
            candidate.IsChildOf(transform))
        {
            return true;
        }

        // The sensor is expected to be a child of SportCar.
        // Exclude the vehicle root and all its child meshes.
        Transform vehicleRoot = transform.parent;

        if (vehicleRoot != null &&
            (candidate == vehicleRoot ||
             candidate.IsChildOf(vehicleRoot)))
        {
            return true;
        }

        return false;
    }

    public void SetShaderData(ComputeShader shader, int kernel)
    {
        if (shader == null || triangleBuffer == null)
            return;

        shader.SetBuffer(
            kernel,
            "SceneTriangles",
            triangleBuffer
        );

        shader.SetInt(
            "triangleCount",
            triangles.Count
        );
    }

    private void ReleaseBuffer()
    {
        if (triangleBuffer != null)
        {
            triangleBuffer.Release();
            triangleBuffer = null;
        }
    }

    private void OnDestroy()
    {
        ReleaseBuffer();
    }
}