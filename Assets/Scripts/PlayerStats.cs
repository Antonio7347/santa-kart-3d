using System;
using System.Collections;
using UnityEngine;

public class PlayerStats : MonoBehaviour
{
    [Header("Vidas del Jugador")]
    public int vidasMaximas = 3;
    public int vidasActuales = 3;

    [Header("Invulnerabilidad")]
    public float tiempoInvulnerabilidad = 1.6f;

    public event Action<int, int> OnVidasActualizadas;
    public event Action OnSinVidas;

    public bool EstaInvulnerable => esInvulnerable;
    public bool EstaVivo => vidasActuales > 0;

    private bool esInvulnerable;
    private Renderer[] renderizadores;
    private PlayerMovement movimiento;

    private void Awake()
    {
        vidasActuales = Mathf.Clamp(vidasActuales, 1, vidasMaximas);
        renderizadores = GetComponentsInChildren<Renderer>(true);
        movimiento = GetComponent<PlayerMovement>();
    }

    private void Start()
    {
        OnVidasActualizadas?.Invoke(vidasActuales, vidasMaximas);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ActualizarVidas(vidasActuales, vidasMaximas);
        }
    }

    public void ReiniciarVidas()
    {
        StopAllCoroutines();
        esInvulnerable = false;
        vidasActuales = vidasMaximas;
        EstablecerVisibilidad(true);
        OnVidasActualizadas?.Invoke(vidasActuales, vidasMaximas);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ActualizarVidas(vidasActuales, vidasMaximas);
        }
    }

    public void RecibirDanio(int danio)
    {
        if (danio <= 0 || esInvulnerable || vidasActuales <= 0)
        {
            return;
        }

        // Si tiene Escudo de Hielo o Turbo Estrella, absorbe el golpe
        if (movimiento != null && movimiento.IntentarAbsorberGolpeConEscudo())
        {
            Debug.Log("[PlayerStats] ¡Escudo de Hielo / Estrella absorbió el golpe!");
            return;
        }

        vidasActuales = Mathf.Max(0, vidasActuales - danio);
        Debug.Log($"[PlayerStats] Danio recibido: {danio}. Vidas actuales: {vidasActuales}/{vidasMaximas}");

        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ReproducirGolpe();
        }

        if (movimiento != null)
        {
            movimiento.AplicarAturdimiento(0.9f);
        }

        OnVidasActualizadas?.Invoke(vidasActuales, vidasMaximas);
        if (GameManager.Instance != null)
        {
            GameManager.Instance.ActualizarVidas(vidasActuales, vidasMaximas);
        }

        if (vidasActuales <= 0)
        {
            if (movimiento != null) movimiento.movimientoHabilitado = false;
            OnSinVidas?.Invoke();
            if (GameManager.Instance != null)
            {
                GameManager.Instance.ActivarGameOver("El Grinch te dejó sin vidas.");
            }
        }
        else
        {
            StartCoroutine(CorrutinaInvulnerabilidad());
        }
    }

    private IEnumerator CorrutinaInvulnerabilidad()
    {
        esInvulnerable = true;
        float tiempoTranscurrido = 0f;
        bool visible = true;

        while (tiempoTranscurrido < tiempoInvulnerabilidad)
        {
            visible = !visible;
            EstablecerVisibilidad(visible);
            yield return new WaitForSeconds(0.11f);
            tiempoTranscurrido += 0.11f;
        }

        EstablecerVisibilidad(true);
        esInvulnerable = false;
    }

    private void EstablecerVisibilidad(bool estado)
    {
        if (renderizadores == null) return;
        for (int i = 0; i < renderizadores.Length; i++)
        {
            if (renderizadores[i] != null && renderizadores[i].gameObject.name != "EscudoVisual")
            {
                renderizadores[i].enabled = estado;
            }
        }
    }
}
