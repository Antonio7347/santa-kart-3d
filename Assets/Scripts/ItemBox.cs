using System.Collections;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ItemBox : MonoBehaviour
{
    public enum TipoPowerUp
    {
        Ninguno,
        TurboEstrella,
        BolaDeNieve,
        EscudoHielo
    }

    [Header("Animacion y Respawn")]
    public float velocidadRotacion = 110f;
    public float tiempoRespawn = 5.5f;

    private Vector3 posicionInicial;
    private bool disponible = true;
    private Renderer[] renderizadores;
    private Collider col;

    private void Awake()
    {
        posicionInicial = transform.position;
        renderizadores = GetComponentsInChildren<Renderer>();
        col = GetComponent<Collider>();
        if (col != null) col.isTrigger = true;
    }

    private void Update()
    {
        if (!disponible) return;
        transform.Rotate(new Vector3(38f, velocidadRotacion, 24f) * Time.deltaTime, Space.Self);
        float yOff = Mathf.Sin(Time.time * 3.2f + posicionInicial.x) * 0.22f;
        transform.position = new Vector3(posicionInicial.x, posicionInicial.y + yOff, posicionInicial.z);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!disponible) return;

        PlayerMovement pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null)
        {
            disponible = false;
            CrearChispasCaja();
            pm.OtorgarPowerUpAleatorio();
            StartCoroutine(CorrutinaRespawn());
            return;
        }

        KartRivalAI rival = other.GetComponentInParent<KartRivalAI>();
        if (rival != null)
        {
            disponible = false;
            CrearChispasCaja();
            rival.AplicarTurboRival(1.2f, 5f);
            StartCoroutine(CorrutinaRespawn());
        }
    }

    private IEnumerator CorrutinaRespawn()
    {
        SetActivoVisual(false);
        yield return new WaitForSeconds(tiempoRespawn);
        SetActivoVisual(true);
        disponible = true;
    }

    private void SetActivoVisual(bool estado)
    {
        if (col != null) col.enabled = estado;
        if (renderizadores == null) return;
        for (int i = 0; i < renderizadores.Length; i++)
        {
            if (renderizadores[i] != null) renderizadores[i].enabled = estado;
        }
    }

    private void CrearChispasCaja()
    {
        GameObject fx = new GameObject("FxItemBox");
        fx.transform.position = transform.position;
        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = 0.55f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(3.5f, 9f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.45f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.85f, 0.15f), new Color(0.25f, 0.95f, 1f));

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 24) });

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.5f;

        ParticleSystemRenderer pr = fx.GetComponent<ParticleSystemRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s != null)
        {
            Material m = new Material(s);
            m.SetColor("_BaseColor", new Color(1f, 0.9f, 0.35f, 1f));
            pr.material = m;
        }

        ps.Play();
        Destroy(fx, 1.3f);
    }
}
