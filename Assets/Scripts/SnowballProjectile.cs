using UnityEngine;

public class SnowballProjectile : MonoBehaviour
{
    public float velocidad = 42f;
    public float tiempoVida = 3.2f;
    public float fuerzaGuia = 5.5f;

    private float vidaRestante;
    private GameObject lanzador;

    public void Inicializar(GameObject quienLanza, Vector3 direccionInicial)
    {
        lanzador = quienLanza;
        vidaRestante = tiempoVida;
        if (direccionInicial.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.LookRotation(direccionInicial.normalized, Vector3.up);
        }
    }

    private void Update()
    {
        vidaRestante -= Time.deltaTime;
        if (vidaRestante <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // Guia suave hacia el rival mas cercano al frente
        KartRivalAI objetivo = BuscarRivalCercanoAlFrente();
        if (objetivo != null)
        {
            Vector3 dirObj = (objetivo.transform.position + Vector3.up * 0.8f - transform.position).normalized;
            Vector3 nuevaDir = Vector3.Slerp(transform.forward, dirObj, fuerzaGuia * Time.deltaTime);
            transform.rotation = Quaternion.LookRotation(nuevaDir, Vector3.up);
        }

        transform.position += transform.forward * (velocidad * Time.deltaTime);
    }

    private KartRivalAI BuscarRivalCercanoAlFrente()
    {
        KartRivalAI[] rivales = FindObjectsByType<KartRivalAI>();
        KartRivalAI mejor = null;
        float mejorDist = 36f;

        for (int i = 0; i < rivales.Length; i++)
        {
            if (rivales[i] == null || rivales[i].gameObject == lanzador) continue;
            Vector3 delta = rivales[i].transform.position - transform.position;
            float d = delta.magnitude;
            if (d < mejorDist && Vector3.Dot(transform.forward, delta.normalized) > 0.35f)
            {
                mejorDist = d;
                mejor = rivales[i];
            }
        }
        return mejor;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (lanzador != null && other.transform.IsChildOf(lanzador.transform))
        {
            return;
        }

        KartRivalAI rival = other.GetComponentInParent<KartRivalAI>();
        if (rival != null)
        {
            rival.RecibirImpactoBolaNieve(2.2f);
            CrearExplosionNieve(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.ReproducirGolpe();
            Destroy(gameObject);
            return;
        }

        EnemyAI enemigo = other.GetComponentInParent<EnemyAI>();
        if (enemigo != null)
        {
            CrearExplosionNieve(transform.position);
            if (AudioManager.Instance != null) AudioManager.Instance.ReproducirGolpe();
            Destroy(gameObject);
            return;
        }

        if (!other.isTrigger)
        {
            CrearExplosionNieve(transform.position);
            Destroy(gameObject);
        }
    }

    private void CrearExplosionNieve(Vector3 pos)
    {
        GameObject fx = new GameObject("FxExplosionNieve");
        fx.transform.position = pos;
        ParticleSystem ps = fx.AddComponent<ParticleSystem>();
        ParticleSystem.MainModule main = ps.main;
        main.duration = 0.5f;
        main.loop = false;
        main.startLifetime = 0.45f;
        main.startSpeed = new ParticleSystem.MinMaxCurve(4f, 11f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.55f);
        main.startColor = new Color(0.75f, 0.96f, 1f, 1f);
        main.gravityModifier = 0.6f;

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, 26) });

        ParticleSystem.ShapeModule sh = ps.shape;
        sh.shapeType = ParticleSystemShapeType.Sphere;
        sh.radius = 0.4f;

        ParticleSystemRenderer pr = fx.GetComponent<ParticleSystemRenderer>();
        Shader s = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (s != null)
        {
            Material m = new Material(s);
            m.SetColor("_BaseColor", new Color(0.85f, 0.97f, 1f, 1f));
            pr.material = m;
        }

        ps.Play();
        Destroy(fx, 1.2f);
    }
}
