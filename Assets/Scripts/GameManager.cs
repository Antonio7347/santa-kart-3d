using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class GameManager : MonoBehaviour
{
    public enum EstadoJuego
    {
        MenuPrincipal,
        CuentaRegresiva,
        Corriendo,
        Pausa,
        Finalizado
    }

    public static GameManager Instance { get; private set; }

    [Header("Configuracion de Carrera")]
    public int totalVueltas = 3;
    public int checkpointsMinimosPorVuelta = 3;

    [Header("Referencias de Escena")]
    public PlayerStats estadisticasJugador;
    public PlayerMovement movimientoJugador;
    public CameraFollow camaraPrincipal;
    public KartRivalAI[] rivales;
    public Transform[] parrillaSalida;

    [Header("UI - Menu Principal")]
    public GameObject panelMenuPrincipal;
    public Text textoDificultadMenu;
    public Text textoBotonSonidoMenu;

    [Header("UI - Cuenta Regresiva")]
    public GameObject panelCuentaRegresiva;
    public Text textoCuentaRegresiva;

    [Header("UI - HUD de Carrera")]
    public GameObject panelHUD;
    public Text textoPosicion;
    public Text textoVuelta;
    public Text textoRegalos;
    public Text textoVidas;
    public Text textoTiempo;
    public Text textoVelocidad;
    public Image barraTurbo;
    public Image fondoItemSlot;
    public Text textoItemSlot;
    public Text textoEstadoEspecial;

    [Header("UI - Minimapa")]
    public RectTransform contenedorMinimapa;
    public RectTransform puntoJugadorMinimapa;
    public RectTransform[] puntosRivalesMinimapa;

    [Header("UI - Pausa")]
    public GameObject panelPausa;
    public Text textoBotonSonidoPausa;

    [Header("UI - Resultados / Victoria / Game Over")]
    public GameObject panelResultados;
    public Text textoTituloResultados;
    public Text textoSubtituloResultados;
    public Text textoEstadisticasResultados;

    public EstadoJuego EstadoActual { get; private set; } = EstadoJuego.MenuPrincipal;
    public bool EstaCorriendo => EstadoActual == EstadoJuego.Corriendo;
    public bool JuegoTerminado => EstadoActual == EstadoJuego.Finalizado;
    public int RegalosRecolectados { get; private set; }
    public int TotalRegalos { get; private set; }

    private int nivelDificultad = 1; // 0 = 50cc, 1 = 100cc, 2 = 150cc
    private int vueltaJugador = 1;
    private int ultimoCheckpointJugador = -1;
    private float tiempoCarrera;
    private int posicionJugador = 1;
    private GiftCollectible[] todosLosRegalos;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        Time.timeScale = 1f;

        if (estadisticasJugador == null) estadisticasJugador = FindAnyObjectByType<PlayerStats>();
        if (movimientoJugador == null) movimientoJugador = FindAnyObjectByType<PlayerMovement>();
        if (camaraPrincipal == null && Camera.main != null) camaraPrincipal = Camera.main.GetComponent<CameraFollow>();
    }

    private void Start()
    {
        todosLosRegalos = FindObjectsByType<GiftCollectible>();
        TotalRegalos = todosLosRegalos.Length;
        IrAlMenuPrincipal();
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        Time.timeScale = 1f;
    }

    public void SeleccionarDificultad50cc() => EstablecerDificultad(0);
    public void SeleccionarDificultad100cc() => EstablecerDificultad(1);
    public void SeleccionarDificultad150cc() => EstablecerDificultad(2);

    private void EstablecerDificultad(int nivel)
    {
        nivelDificultad = Mathf.Clamp(nivel, 0, 2);
        ActualizarTextoDificultad();
        if (AudioManager.Instance != null) AudioManager.Instance.ReproducirObjeto();
    }

    public void AlternarSonido()
    {
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.AlternarSilencio();
        }
        ActualizarTextosSonido();
    }

    public void IrAlMenuPrincipal()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;
        EstadoActual = EstadoJuego.MenuPrincipal;

        PosicionarKartsEnParrilla();
        if (movimientoJugador != null) movimientoJugador.movimientoHabilitado = false;
        if (rivales != null)
        {
            for (int i = 0; i < rivales.Length; i++)
            {
                if (rivales[i] != null) rivales[i].EstablecerCarreraActiva(false);
            }
        }

        if (camaraPrincipal != null) camaraPrincipal.modoMenuCinematico = true;

        MostrarSoloPanel(panelMenuPrincipal);
        if (panelHUD != null) panelHUD.SetActive(false);
        if (panelCuentaRegresiva != null) panelCuentaRegresiva.SetActive(false);

        ActualizarTextoDificultad();
        ActualizarTextosSonido();
    }

    public void IniciarCarrera()
    {
        StopAllCoroutines();
        Time.timeScale = 1f;

        RegalosRecolectados = 0;
        vueltaJugador = 1;
        ultimoCheckpointJugador = -1;
        tiempoCarrera = 0f;
        posicionJugador = 1;

        if (todosLosRegalos != null)
        {
            for (int i = 0; i < todosLosRegalos.Length; i++)
            {
                if (todosLosRegalos[i] != null) todosLosRegalos[i].ReiniciarRegalo();
            }
        }

        if (estadisticasJugador != null) estadisticasJugador.ReiniciarVidas();
        PosicionarKartsEnParrilla();

        if (camaraPrincipal != null)
        {
            camaraPrincipal.modoMenuCinematico = false;
            camaraPrincipal.EnfocarInstantaneoEnObjetivo();
        }

        MostrarSoloPanel(null);
        if (panelHUD != null) panelHUD.SetActive(true);
        ActualizarHUDCompleto();
        ActualizarMinimapa();

        StartCoroutine(CorrutinaCuentaRegresiva());
    }

    public void AlternarPausa()
    {
        if (EstadoActual == EstadoJuego.Corriendo)
        {
            EstadoActual = EstadoJuego.Pausa;
            Time.timeScale = 0f;
            if (panelPausa != null) panelPausa.SetActive(true);
            ActualizarTextosSonido();
        }
        else if (EstadoActual == EstadoJuego.Pausa)
        {
            EstadoActual = EstadoJuego.Corriendo;
            Time.timeScale = 1f;
            if (panelPausa != null) panelPausa.SetActive(false);
        }
    }

    public void ReiniciarEscena()
    {
        IniciarCarrera();
    }

    public void RecargarEscenaCompleta()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private IEnumerator CorrutinaCuentaRegresiva()
    {
        EstadoActual = EstadoJuego.CuentaRegresiva;
        if (panelCuentaRegresiva != null) panelCuentaRegresiva.SetActive(true);

        string[] pasos = new string[] { "3", "2", "1", "¡YA!" };
        Color[] colores = new Color[] {
            new Color(1f, 0.35f, 0.35f),
            new Color(1f, 0.72f, 0.20f),
            new Color(1f, 0.94f, 0.25f),
            new Color(0.25f, 1f, 0.55f)
        };

        for (int i = 0; i < pasos.Length; i++)
        {
            bool esYa = (i == pasos.Length - 1);
            if (textoCuentaRegresiva != null)
            {
                textoCuentaRegresiva.text = pasos[i];
                textoCuentaRegresiva.color = colores[i];
                textoCuentaRegresiva.transform.localScale = Vector3.one * 1.6f;
            }
            if (AudioManager.Instance != null) AudioManager.Instance.ReproducirCuentaRegresiva(esYa);

            if (esYa)
            {
                ComenzarMovimientoCarrera();
            }

            float t = 0f;
            float dur = esYa ? 0.65f : 0.85f;
            while (t < dur)
            {
                t += Time.deltaTime;
                if (textoCuentaRegresiva != null)
                {
                    float s = Mathf.Lerp(1.6f, 1.0f, Mathf.Clamp01(t * 4f));
                    textoCuentaRegresiva.transform.localScale = Vector3.one * s;
                }
                yield return null;
            }
        }

        if (panelCuentaRegresiva != null) panelCuentaRegresiva.SetActive(false);
    }

    private void ComenzarMovimientoCarrera()
    {
        EstadoActual = EstadoJuego.Corriendo;
        if (movimientoJugador != null) movimientoJugador.movimientoHabilitado = true;
        if (rivales != null)
        {
            for (int i = 0; i < rivales.Length; i++)
            {
                if (rivales[i] != null) rivales[i].EstablecerCarreraActiva(true);
            }
        }
    }

    private void PosicionarKartsEnParrilla()
    {
        float multPlayer = (nivelDificultad == 0) ? 0.88f : (nivelDificultad == 1 ? 1.0f : 1.14f);
        float multRival = (nivelDificultad == 0) ? 0.84f : (nivelDificultad == 1 ? 0.98f : 1.12f);

        if (movimientoJugador != null)
        {
            movimientoJugador.ConfigurarCilindrada(multPlayer);
            Vector3 posP = (parrillaSalida != null && parrillaSalida.Length > 0 && parrillaSalida[0] != null)
                ? parrillaSalida[0].position : new Vector3(-56f, 1.2f, -4f);
            Quaternion rotP = (parrillaSalida != null && parrillaSalida.Length > 0 && parrillaSalida[0] != null)
                ? parrillaSalida[0].rotation : Quaternion.identity;
            movimientoJugador.ReiniciarParaCarrera(posP, rotP);
        }

        if (rivales != null)
        {
            for (int i = 0; i < rivales.Length; i++)
            {
                if (rivales[i] == null) continue;
                int slot = i + 1;
                Vector3 posR = (parrillaSalida != null && slot < parrillaSalida.Length && parrillaSalida[slot] != null)
                    ? parrillaSalida[slot].position : new Vector3(-60f + i * 3f, 0.1f, -8f - i * 3f);
                Quaternion rotR = (parrillaSalida != null && slot < parrillaSalida.Length && parrillaSalida[slot] != null)
                    ? parrillaSalida[slot].rotation : Quaternion.identity;
                rivales[i].ReiniciarCarrera(posR, rotR, multRival);
            }
        }
    }

    private void Update()
    {
        Keyboard kb = Keyboard.current;
        if (kb != null)
        {
            if (kb.escapeKey.wasPressedThisFrame || kb.pKey.wasPressedThisFrame)
            {
                if (EstadoActual == EstadoJuego.Corriendo || EstadoActual == EstadoJuego.Pausa)
                {
                    AlternarPausa();
                }
            }
            else if (EstadoActual == EstadoJuego.Finalizado && kb.rKey.wasPressedThisFrame)
            {
                IniciarCarrera();
            }
        }

        if (EstadoActual != EstadoJuego.Corriendo) return;

        tiempoCarrera += Time.deltaTime;
        ActualizarPosicionCarrera();
        ActualizarHUDCompleto();
        ActualizarMinimapa();
    }

    public void RegistrarPasoCheckpointJugador(int indice, bool esMeta)
    {
        if (EstadoActual != EstadoJuego.Corriendo) return;

        if (!esMeta)
        {
            if (indice > ultimoCheckpointJugador)
            {
                ultimoCheckpointJugador = indice;
            }
        }
        else
        {
            if (ultimoCheckpointJugador >= checkpointsMinimosPorVuelta - 1)
            {
                ultimoCheckpointJugador = -1;
                vueltaJugador++;

                if (vueltaJugador > totalVueltas)
                {
                    FinalizarCarreraEnMeta();
                }
                else
                {
                    if (AudioManager.Instance != null) AudioManager.Instance.ReproducirVuelta();
                    StartCoroutine(MostrarBannerTemporal($"¡VUELTA {vueltaJugador} / {totalVueltas}!"));
                }
            }
        }
    }

    public void RecolectarRegalo()
    {
        if (EstadoActual != EstadoJuego.Corriendo) return;
        RegalosRecolectados++;
        if (textoRegalos != null) textoRegalos.text = $"Regalos: {RegalosRecolectados} / {TotalRegalos}";
    }

    public void ActualizarVidas(int vidasActuales, int vidasMaximas)
    {
        if (textoVidas != null)
        {
            textoVidas.text = $"Vidas: {vidasActuales}";
        }
    }

    public void ActivarGameOver(string motivo = "Has perdido todas tus vidas.")
    {
        if (EstadoActual == EstadoJuego.Finalizado) return;
        EstadoActual = EstadoJuego.Finalizado;

        if (movimientoJugador != null) movimientoJugador.movimientoHabilitado = false;
        if (AudioManager.Instance != null) AudioManager.Instance.ReproducirGolpe();

        if (panelResultados != null) panelResultados.SetActive(true);
        if (textoTituloResultados != null)
        {
            textoTituloResultados.text = "GAME OVER";
            textoTituloResultados.color = new Color(1f, 0.32f, 0.32f);
        }
        if (textoSubtituloResultados != null) textoSubtituloResultados.text = motivo;
        if (textoEstadisticasResultados != null)
        {
            textoEstadisticasResultados.text = $"Tiempo: {FormatearTiempo(tiempoCarrera)}   |   Regalos: {RegalosRecolectados} / {TotalRegalos}";
        }
    }

    private void FinalizarCarreraEnMeta()
    {
        EstadoActual = EstadoJuego.Finalizado;
        if (movimientoJugador != null) movimientoJugador.movimientoHabilitado = false;
        if (AudioManager.Instance != null) AudioManager.Instance.ReproducirVictoria();

        if (panelResultados != null) panelResultados.SetActive(true);

        string medalla;
        Color colTitulo;
        if (posicionJugador == 1) { medalla = "¡1º LUGAR — CAMPEÓN DE NAVIDAD!"; colTitulo = new Color(1f, 0.86f, 0.22f); }
        else if (posicionJugador == 2) { medalla = "¡2º LUGAR — MEDALLA DE PLATA!"; colTitulo = new Color(0.84f, 0.90f, 0.98f); }
        else if (posicionJugador == 3) { medalla = "¡3º LUGAR — MEDALLA DE BRONCE!"; colTitulo = new Color(0.96f, 0.62f, 0.30f); }
        else { medalla = "4º LUGAR — ¡INTÉNTALO DE NUEVO!"; colTitulo = new Color(1f, 0.45f, 0.45f); }

        if (textoTituloResultados != null)
        {
            textoTituloResultados.text = medalla;
            textoTituloResultados.color = colTitulo;
        }
        if (textoSubtituloResultados != null)
        {
            textoSubtituloResultados.text = "¡Completaste las 3 vueltas del Grand Prix del Polo Norte!";
        }
        if (textoEstadisticasResultados != null)
        {
            textoEstadisticasResultados.text = $"Tiempo Final: {FormatearTiempo(tiempoCarrera)}   |   Regalos: {RegalosRecolectados} / {TotalRegalos}";
        }
    }

    private void ActualizarPosicionCarrera()
    {
        if (movimientoJugador == null || TrackData.Instance == null) return;

        float distCentro;
        float progEnVuelta = TrackData.Instance.CalcularProgresoEnVuelta(movimientoJugador.transform.position, out distCentro);
        // Evita salto en linea de meta antes de completar checkpoints
        if (ultimoCheckpointJugador < 0 && progEnVuelta > 0.75f) progEnVuelta -= 1f;
        float progresoJugador = (vueltaJugador - 1) + progEnVuelta;

        int pos = 1;
        if (rivales != null)
        {
            for (int i = 0; i < rivales.Length; i++)
            {
                if (rivales[i] != null && rivales[i].ProgresoTotal > progresoJugador)
                {
                    pos++;
                }
            }
        }
        posicionJugador = pos;
    }

    private void ActualizarHUDCompleto()
    {
        if (textoPosicion != null)
        {
            textoPosicion.text = $"{posicionJugador}º / 4";
            if (posicionJugador == 1) textoPosicion.color = new Color(1f, 0.86f, 0.22f);
            else if (posicionJugador == 2) textoPosicion.color = new Color(0.85f, 0.92f, 1f);
            else if (posicionJugador == 3) textoPosicion.color = new Color(0.95f, 0.60f, 0.30f);
            else textoPosicion.color = new Color(1f, 0.42f, 0.42f);
        }

        if (textoVuelta != null) textoVuelta.text = $"Vuelta {Mathf.Min(vueltaJugador, totalVueltas)} / {totalVueltas}";
        if (textoRegalos != null) textoRegalos.text = $"Regalos: {RegalosRecolectados} / {TotalRegalos}";
        if (textoTiempo != null) textoTiempo.text = FormatearTiempo(tiempoCarrera);

        if (movimientoJugador != null)
        {
            if (textoVelocidad != null)
            {
                textoVelocidad.text = $"{Mathf.RoundToInt(movimientoJugador.VelocidadActualKmh)} KM/H";
            }

            if (barraTurbo != null)
            {
                float fill = movimientoJugador.EstaDerrapando ? movimientoJugador.CargaDerrape :
                             (movimientoJugador.TieneTurboActivo ? 1f : movimientoJugador.VelocidadNormalizada * 0.6f);
                barraTurbo.fillAmount = Mathf.Clamp01(fill);

                if (movimientoJugador.TieneTurboActivo) barraTurbo.color = new Color(1f, 0.85f, 0.15f);
                else if (movimientoJugador.NivelMiniTurbo >= 3) barraTurbo.color = new Color(0.85f, 0.25f, 1f);
                else if (movimientoJugador.NivelMiniTurbo == 2) barraTurbo.color = new Color(1f, 0.55f, 0.12f);
                else if (movimientoJugador.NivelMiniTurbo == 1) barraTurbo.color = new Color(0.20f, 0.88f, 1f);
                else barraTurbo.color = new Color(0.25f, 0.72f, 0.98f);
            }

            if (textoItemSlot != null && fondoItemSlot != null)
            {
                switch (movimientoJugador.ItemActual)
                {
                    case ItemBox.TipoPowerUp.TurboEstrella:
                        textoItemSlot.text = "★ ESTRELLA\n[SHIFT / E]";
                        fondoItemSlot.color = new Color(0.85f, 0.62f, 0.06f, 0.92f);
                        break;
                    case ItemBox.TipoPowerUp.BolaDeNieve:
                        textoItemSlot.text = "❄ BOLA NIEVE\n[SHIFT / E]";
                        fondoItemSlot.color = new Color(0.12f, 0.55f, 0.88f, 0.92f);
                        break;
                    case ItemBox.TipoPowerUp.EscudoHielo:
                        textoItemSlot.text = "◆ ESCUDO\n[SHIFT / E]";
                        fondoItemSlot.color = new Color(0.10f, 0.72f, 0.68f, 0.92f);
                        break;
                    default:
                        textoItemSlot.text = "OBJETO\nVACÍO";
                        fondoItemSlot.color = new Color(0.08f, 0.14f, 0.28f, 0.82f);
                        break;
                }
            }
        }
    }

    private void ActualizarMinimapa()
    {
        if (contenedorMinimapa == null || TrackData.Instance == null) return;
        Vector2 tam = contenedorMinimapa.rect.size;

        if (puntoJugadorMinimapa != null && movimientoJugador != null)
        {
            Vector2 n = TrackData.Instance.MundoAMinimapaNormalizado(movimientoJugador.transform.position);
            puntoJugadorMinimapa.anchoredPosition = new Vector2((n.x - 0.5f) * tam.x, (n.y - 0.5f) * tam.y);
        }

        if (rivales != null && puntosRivalesMinimapa != null)
        {
            int count = Mathf.Min(rivales.Length, puntosRivalesMinimapa.Length);
            for (int i = 0; i < count; i++)
            {
                if (rivales[i] == null || puntosRivalesMinimapa[i] == null) continue;
                Vector2 n = TrackData.Instance.MundoAMinimapaNormalizado(rivales[i].transform.position);
                puntosRivalesMinimapa[i].anchoredPosition = new Vector2((n.x - 0.5f) * tam.x, (n.y - 0.5f) * tam.y);
            }
        }
    }

    private IEnumerator MostrarBannerTemporal(string mensaje)
    {
        if (textoEstadoEspecial == null) yield break;
        textoEstadoEspecial.text = mensaje;
        textoEstadoEspecial.gameObject.SetActive(true);
        yield return new WaitForSeconds(2.0f);
        textoEstadoEspecial.gameObject.SetActive(false);
    }

    private void MostrarSoloPanel(GameObject panelActivo)
    {
        if (panelMenuPrincipal != null) panelMenuPrincipal.SetActive(panelActivo == panelMenuPrincipal);
        if (panelPausa != null) panelPausa.SetActive(panelActivo == panelPausa);
        if (panelResultados != null) panelResultados.SetActive(panelActivo == panelResultados);
    }

    private void ActualizarTextoDificultad()
    {
        if (textoDificultadMenu == null) return;
        string[] nombres = new string[] { "Categoría seleccionada: 50cc (Fácil)", "Categoría seleccionada: 100cc (Normal)", "Categoría seleccionada: 150cc (Experto)" };
        textoDificultadMenu.text = nombres[nivelDificultad];
    }

    private void ActualizarTextosSonido()
    {
        bool mute = AudioManager.Instance != null && AudioManager.Instance.Silenciado;
        string etiqueta = mute ? "Sonido: APAGADO" : "Sonido: ENCENDIDO";
        if (textoBotonSonidoMenu != null) textoBotonSonidoMenu.text = etiqueta;
        if (textoBotonSonidoPausa != null) textoBotonSonidoPausa.text = etiqueta;
    }

    private string FormatearTiempo(float segundos)
    {
        int mins = Mathf.FloorToInt(segundos / 60f);
        int segs = Mathf.FloorToInt(segundos % 60f);
        int cent = Mathf.FloorToInt((segundos * 100f) % 100f);
        return $"{mins:00}:{segs:00}.{cent:00}";
    }
}
