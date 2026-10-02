using UnityEngine;

public class LiDARPointCloud : MonoBehaviour
{
    [Header("Point Cloud Display")]

    [SerializeField]
    private float pointSize = 0.04f;


    [Header("Range Colouring")]

    [SerializeField]
    private float minimumDisplayRange = 0.5f;

    [SerializeField]
    private float maximumDisplayRange = 40f;

    [SerializeField]
    private Color nearRangeColor = Color.cyan;

    [SerializeField]
    private Color farRangeColor = Color.red;


    private ParticleSystem pointCloud;

    private ParticleSystem.Particle[] particles;

    private const float ParticleLifetime = 100000f;


    // ------------------------------------------------------------
    // INITIALIZATION
    // ------------------------------------------------------------

    private void Awake()
    {
        CreateRenderer();
    }


    // ------------------------------------------------------------
    // CREATE PARTICLE SYSTEM
    // ------------------------------------------------------------

    private void CreateRenderer()
    {
        pointCloud =
            gameObject.AddComponent<ParticleSystem>();


        var main =
            pointCloud.main;

        main.loop = false;

        main.playOnAwake = false;

        main.startLifetime =
            ParticleLifetime;

        main.startSpeed = 0f;

        main.startSize =
            pointSize;

        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.startColor =
            Color.white;


        // --------------------------------------------------------
        // We manually control all particles.
        // --------------------------------------------------------

        var emission =
            pointCloud.emission;

        emission.enabled = false;


        // --------------------------------------------------------
        // Configure particle renderer.
        // --------------------------------------------------------

        var renderer =
            pointCloud.GetComponent<ParticleSystemRenderer>();


        Shader shader =
            Shader.Find(
                "Universal Render Pipeline/Particles/Unlit"
            );


        if (shader == null)
        {
            shader =
                Shader.Find(
                    "Particles/Standard Unlit"
                );
        }


        if (shader != null)
        {
            Material material =
                new Material(shader);

            // White material allows the individual
            // particle colours to be visible.

            material.color =
                Color.white;

            renderer.material =
                material;
        }
        else
        {
            Debug.LogError(
                "LiDAR Point Cloud: " +
                "Could not find particle shader."
            );
        }


        pointCloud.Play();
    }


    // ------------------------------------------------------------
    // RANGE → COLOUR
    // ------------------------------------------------------------

    private Color GetRangeColor(float range)
    {
        float normalizedRange =
            Mathf.InverseLerp(
                minimumDisplayRange,
                maximumDisplayRange,
                range
            );


        return Color.Lerp(
            nearRangeColor,
            farRangeColor,
            normalizedRange
        );
    }


    // ------------------------------------------------------------
    // UPDATE POINT CLOUD
    // ------------------------------------------------------------

    public void SetPoints(
        Vector3[] measuredPoints,
        float[] measuredRanges
    )
    {
        if (
            measuredPoints == null ||
            measuredRanges == null
        )
        {
            return;
        }


        if (
            measuredPoints.Length !=
            measuredRanges.Length
        )
        {
            Debug.LogError(
                "LiDAR Point Cloud: " +
                "Point and range arrays have different lengths."
            );

            return;
        }


        // --------------------------------------------------------
        // Allocate particle array only when necessary.
        // --------------------------------------------------------

        if (
            particles == null ||
            particles.Length != measuredPoints.Length
        )
        {
            particles =
                new ParticleSystem.Particle[
                    measuredPoints.Length
                ];


            var main =
                pointCloud.main;

            main.maxParticles =
                measuredPoints.Length;
        }


        int validPoints = 0;


        // --------------------------------------------------------
        // Convert LiDAR measurements into particles.
        // --------------------------------------------------------

        for (
            int i = 0;
            i < measuredPoints.Length;
            i++
        )
        {
            // ----------------------------------------------------
            // Invalid LiDAR return.
            // ----------------------------------------------------

            if (measuredRanges[i] <= 0f)
            {
                continue;
            }


            ParticleSystem.Particle particle =
                particles[validPoints];


            // ----------------------------------------------------
            // Position
            // ----------------------------------------------------

            particle.position =
                measuredPoints[i];


            // ----------------------------------------------------
            // Colour by measured range
            // ----------------------------------------------------

            particle.startColor =
                GetRangeColor(
                    measuredRanges[i]
                );


            // ----------------------------------------------------
            // Point size
            // ----------------------------------------------------

            particle.startSize =
                pointSize;


            // ----------------------------------------------------
            // Lifetime
            // ----------------------------------------------------

            particle.startLifetime =
                ParticleLifetime;

            particle.remainingLifetime =
                ParticleLifetime;


            // ----------------------------------------------------
            // No particle motion
            // ----------------------------------------------------

            particle.velocity =
                Vector3.zero;


            particles[validPoints] =
                particle;


            validPoints++;
        }


        // --------------------------------------------------------
        // Update existing Particle System.
        // --------------------------------------------------------

        pointCloud.SetParticles(
            particles,
            validPoints
        );
    }
}