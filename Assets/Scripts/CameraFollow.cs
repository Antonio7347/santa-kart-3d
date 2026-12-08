using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class CameraFollow : MonoBehaviour
{
    [Header("Seguimiento en Tercera Persona (Mario Kart)")]
    public Transform objetivo;
    public Vector3 distancia = new Vector3(0f, 5.2f, -9.5f);
    public float suavidad = 8f;
    public float fovBase = 62f;
    public float fovTurbo = 76f;

    [Header("Camara Cinematica del Menu")]
    public bool modoMenuCinematico = true;
    public Vector3 centroOrbitaMenu = new Vector3(-20f, 3f, 0f);
    public float radioOrbitaMenu = 52f;
    public float alturaOrbitaMenu = 22f;
    public float velocidadOrbitaMenu = 0.18f;

    [Header("Post-Procesado Dinamico")]
    public Volume volumenGlobal;

    private Camera cam;
    private PlayerMovement playerMovement;
    private ChromaticAberration aberracion;
    private float anguloOrbita;
    private float tiempoSacudida;
    private float intensidadSacudida;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        if (objetivo != null)
        {
            playerMovement = objetivo.GetComponent<PlayerMovement>();
        }
        if (volumenGlobal != null && volumenGlobal.profile != null)
        {
            volumenGlobal.profile.TryGet(out aberracion);
        }
    }

    private void Start()
    {
        if (modoMenuCinematico)
        {
            anguloOrbita = 3.65f;
            transform.position = CalcularPosicionOrbita(anguloOrbita);
            transform.LookAt(centroOrbitaMenu);
        }
    }

    private Vector3 CalcularPosicionOrbita(float ang)
    {
        return new Vector3(
            centroOrbitaMenu.x + Mathf.Cos(ang) * radioOrbitaMenu,
            alturaOrbitaMenu + Mathf.Sin(ang * 1.5f) * 2.5f,
            centroOrbitaMenu.z + Mathf.Sin(ang) * radioOrbitaMenu
        );
    }

    public void ActivarSacudida(float intensidad, float duracion)
    {
        intensidadSacudida = Mathf.Max(intensidadSacudida, intensidad);
        tiempoSacudida = Mathf.Max(tiempoSacudida, duracion);
    }

    public void EnfocarInstantaneoEnObjetivo()
    {
        if (objetivo == null) return;
        transform.position = objetivo.TransformPoint(distancia);
        transform.LookAt(objetivo.position + objetivo.forward * 5f + Vector3.up * 1.4f);
    }

    private void LateUpdate()
    {
        if (modoMenuCinematico)
        {
            anguloOrbita += velocidadOrbitaMenu * Time.unscaledDeltaTime;
            Vector3 posOrbita = CalcularPosicionOrbita(anguloOrbita);
            transform.position = Vector3.Lerp(transform.position, posOrbita, Time.unscaledDeltaTime * 3f);
            transform.LookAt(centroOrbitaMenu);
            if (cam != null) cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 56f, Time.unscaledDeltaTime * 3f);
            return;
        }

        if (objetivo == null) return;

        if (playerMovement == null)
        {
            playerMovement = objetivo.GetComponent<PlayerMovement>();
        }

        // Seguimiento dinamico detras del trineo estilo Mario Kart
        Vector3 posicionDeseada = objetivo.TransformPoint(distancia);
        posicionDeseada.y = Mathf.Max(posicionDeseada.y, 1.5f);

        transform.position = Vector3.Lerp(transform.position, posicionDeseada, suavidad * Time.deltaTime);

        Vector3 puntoMira = objetivo.position + objetivo.forward * 5.5f + Vector3.up * 1.5f;
        Quaternion rotDeseada = Quaternion.LookRotation(puntoMira - transform.position, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, rotDeseada, (suavidad + 2f) * Time.deltaTime);

        // Sacudida de camara por turbo / choque
        if (tiempoSacudida > 0f)
        {
            tiempoSacudida -= Time.deltaTime;
            transform.position += Random.insideUnitSphere * intensidadSacudida;
            if (tiempoSacudida <= 0f) intensidadSacudida = 0f;
        }

        // FOV dinamico + Aberracion Cromatica durante Turbo
        bool enTurbo = playerMovement != null && playerMovement.TieneTurboActivo;
        float factorVel = playerMovement != null ? playerMovement.VelocidadNormalizada : 0f;
        float fovObjetivo = enTurbo ? fovTurbo : Mathf.Lerp(fovBase, fovBase + 6f, factorVel);

        if (cam != null)
        {
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, fovObjetivo, Time.deltaTime * 6f);
        }

        if (aberracion != null)
        {
            float abObj = enTurbo ? 0.32f : 0.04f;
            aberracion.intensity.value = Mathf.Lerp(aberracion.intensity.value, abObj, Time.deltaTime * 6f);
        }
    }
}
