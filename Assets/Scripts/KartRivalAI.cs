using UnityEngine;

public class KartRivalAI : MonoBehaviour
{
    [Header("Identidad del Rival")]
    public string nombreRival = "El Grinch";
    public Color colorMinimapa = Color.green;

    [Header("Conduccion")]
    public float velocidadBase = 21.5f;
    public float aceleracion = 15f;
    public float velocidadGiro = 5.5f;
    public float desplazamientoCarril = 0f;
    public Transform visualKart;

    public int VueltaActual { get; private set; } = 1;
    public float ProgresoTotal { get; private set; }
    public bool TerminoCarrera { get; private set; }

    private int indiceWaypoint;
    private int ultimoCheckpoint = -1;
    private float velocidadActual;
    private float multiplicadorDificultad = 1f;
    private float temporizadorTurbo;
    private float velocidadExtraTurbo;
    private float temporizadorAturdido;
    private float faseCarril;
    private bool carreraActiva;

    public void ReiniciarCarrera(Vector3 pos, Quaternion rot, float multDificultad)
    {
        transform.position = pos;
        transform.rotation = rot;
        multiplicadorDificultad = multDificultad;
        indiceWaypoint = 1;
        ultimoCheckpoint = -1;
        VueltaActual = 1;
        ProgresoTotal = 0f;
        TerminoCarrera = false;
        velocidadActual = 0f;
        temporizadorTurbo = 0f;
        velocidadExtraTurbo = 0f;
        temporizadorAturdido = 0f;
        faseCarril = Random.Range(0f, 6.28f);
        carreraActiva = false;
        if (visualKart != null) visualKart.localRotation = Quaternion.identity;
    }

    public void EstablecerCarreraActiva(bool activa)
    {
        carreraActiva = activa;
    }

    public void AplicarTurboRival(float duracion, float extraVel)
    {
        temporizadorTurbo = Mathf.Max(temporizadorTurbo, duracion);
        velocidadExtraTurbo = Mathf.Max(velocidadExtraTurbo, extraVel);
    }

    public void RecibirImpactoBolaNieve(float duracion)
    {
        temporizadorAturdido = Mathf.Max(temporizadorAturdido, duracion);
        velocidadActual *= 0.25f;
    }

    public void RegistrarPasoCheckpoint(int indice, bool esMeta)
    {
        if (TerminoCarrera) return;

        if (!esMeta)
        {
            if (indice > ultimoCheckpoint)
            {
                ultimoCheckpoint = indice;
            }
        }
        else
        {
            if (ultimoCheckpoint >= 2)
            {
                ultimoCheckpoint = -1;
                VueltaActual++;
                if (GameManager.Instance != null && VueltaActual > GameManager.Instance.totalVueltas)
                {
                    TerminoCarrera = true;
                }
            }
        }
    }

    private void Update()
    {
        if (!carreraActiva || TrackData.Instance == null || TrackData.Instance.CantidadWaypoints == 0)
        {
            return;
        }

        if (temporizadorTurbo > 0f) temporizadorTurbo -= Time.deltaTime;
        if (temporizadorAturdido > 0f) temporizadorAturdido -= Time.deltaTime;

        Vector3 wpActual = TrackData.Instance.ObtenerWaypoint(indiceWaypoint);
        Vector3 wpSig = TrackData.Instance.ObtenerWaypoint(indiceWaypoint + 1);
        Vector3 tangente = (wpSig - wpActual).normalized;
        Vector3 derecha = Vector3.Cross(Vector3.up, tangente).normalized;

        // Carril dinamico para adelantamientos naturales
        float carrilDinamico = desplazamientoCarril + Mathf.Sin(Time.time * 0.55f + faseCarril) * 2.2f;
        Vector3 objetivo = wpActual + derecha * carrilDinamico;
        objetivo.y = transform.position.y;

        Vector3 dir = objetivo - transform.position;
        dir.y = 0f;
        if (dir.magnitude < 7.5f)
        {
            indiceWaypoint = (indiceWaypoint + 1) % TrackData.Instance.CantidadWaypoints;
        }

        if (dir.sqrMagnitude > 0.01f)
        {
            Quaternion rotObj = Quaternion.LookRotation(dir.normalized, Vector3.up);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotObj, velocidadGiro * Time.deltaTime);
        }

        float velObj = velocidadBase * multiplicadorDificultad;
        if (temporizadorTurbo > 0f) velObj += velocidadExtraTurbo;
        if (temporizadorAturdido > 0f) velObj *= 0.3f;
        if (TerminoCarrera) velObj *= 0.65f;

        velocidadActual = Mathf.MoveTowards(velocidadActual, velObj, aceleracion * Time.deltaTime);
        Vector3 pos = transform.position + transform.forward * (velocidadActual * Time.deltaTime);
        pos.y = 0.05f;
        transform.position = pos;

        // Animacion visual (inclinacion en curvas o trompo por bola de nieve)
        if (visualKart != null)
        {
            if (temporizadorAturdido > 0f)
            {
                visualKart.Rotate(0f, 560f * Time.deltaTime, 0f, Space.Self);
            }
            else
            {
                float anguloCurva = Vector3.SignedAngle(transform.forward, dir.normalized, Vector3.up);
                float roll = Mathf.Clamp(-anguloCurva * 0.35f, -14f, 14f);
                visualKart.localRotation = Quaternion.Slerp(visualKart.localRotation, Quaternion.Euler(0f, 0f, roll), Time.deltaTime * 8f);
            }
        }

        float distCentro;
        float progVuelta = TrackData.Instance.CalcularProgresoEnVuelta(transform.position, out distCentro);
        ProgresoTotal = (VueltaActual - 1) + progVuelta;
    }
}
