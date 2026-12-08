using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class GiftCollectible : MonoBehaviour
{
    [Header("Animacion del Regalo")]
    public float velocidadRotacion = 95f;
    public float amplitudFlotacion = 0.18f;
    public float frecuenciaFlotacion = 2.6f;

    private Vector3 posicionInicial;
    private bool recolectado;
    private Renderer[] renderizadores;
    private Collider col;

    private void Awake()
    {
        posicionInicial = transform.position;
        renderizadores = GetComponentsInChildren<Renderer>();
        col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    public void ReiniciarRegalo()
    {
        recolectado = false;
        if (col != null) col.enabled = true;
        if (renderizadores != null)
        {
            for (int i = 0; i < renderizadores.Length; i++)
            {
                if (renderizadores[i] != null) renderizadores[i].enabled = true;
            }
        }
    }

    private void Update()
    {
        if (recolectado) return;
        transform.Rotate(0f, velocidadRotacion * Time.deltaTime, 0f, Space.World);
        float offsetY = Mathf.Sin(Time.time * frecuenciaFlotacion + posicionInicial.z) * amplitudFlotacion;
        transform.position = new Vector3(posicionInicial.x, posicionInicial.y + offsetY, posicionInicial.z);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (recolectado) return;

        PlayerMovement pm = other.GetComponentInParent<PlayerMovement>();
        if (other.CompareTag("Player") || pm != null)
        {
            recolectado = true;
            if (pm != null) pm.SumarBonoRegalo();
            if (AudioManager.Instance != null) AudioManager.Instance.ReproducirRegalo();
            CrearExplosionDorada();

            if (GameManager.Instance != null)
            {
                GameManager.Instance.RecolectarRegalo();
            }

            if (col != null) col.enabled = false;
            if (renderizadores != null)
            {
                for (int i = 0; i < renderizadores.Length; i++)
                {
                    if (renderizadores[i] != null) renderizadores[i].enabled = false;
                }
            }
        }
    }

    private void CrearExplosionDorada()
    {
        GameObject fx = new GameObject("FxRegalo");
        fx.transform.position = transform.position;
        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.45f;
        main.loop = false;
        main.startLifetime = 0.55f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3f, 8.5f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.42f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.15f), new Color(1f, 0.25f, 0.25f));

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 20) });

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.35f;

        ParticleSystemRenderer pr = fx.GetComponent<ParticleSystemRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s != null)
        {
            Material m = new Material(s);
            m.SetColor("_BaseColor", new Color(1f, 0.9f, 0.25f, 1f));
            pr.material = m;
        }

        ps.Play();
        Destroy(fx, 1.2f);
    }
}
