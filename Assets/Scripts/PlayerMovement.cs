using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Configuracion Base (Compatible Practica + Mario Kart)")]
    public float velocidad = 24f;
    public float velocidadReversa = 9f;
    public float aceleracion = 18f;
    public float frenado = 28f;
    public float velocidadRotacion = 95f;
    public float fuerzaSalto = 2.6f;
    public float gravedad = -22f;

    [Header("Referencias Visuales y VFX")]
    public Transform visualTrineo;
    public Transform visualReno;
    public GameObject escudoVisual;
    public ParticleSystem particulasTurbo;
    public ParticleSystem particulasDerrape;
    public ParticleSystem particulasEstrella;
    public TrailRenderer estelaIzquierda;
    public TrailRenderer estelaDerecha;
    public Material materialBolaNieve;

    [HideInInspector]
    public bool movimientoHabilitado = false;

    public float VelocidadActual { get; private set; }
    public float VelocidadActualKmh => Mathf.Abs(VelocidadActual) * 5.2f;
    public float VelocidadNormalizada => Mathf.Clamp01(Mathf.Abs(VelocidadActual) / Mathf.Max(1f, velocidad + 10f));
    public bool EstaDerrapando { get; private set; }
    public float CargaDerrape => Mathf.Clamp01(tiempoDerrape / 2.1f);
    public int NivelMiniTurbo { get; private set; }
    public bool TieneTurboActivo => temporizadorTurbo > 0f || temporizadorEstrella > 0f;
    public bool TieneEstrellaActiva => temporizadorEstrella > 0f;
    public bool TieneEscudoActivo => escudoActivo;
    public ItemBox.TipoPowerUp ItemActual { get; private set; } = ItemBox.TipoPowerUp.Ninguno;
    public bool RuletaActiva { get; private set; }

    private CharacterController controlador;
    private float velocidadVertical;
    private float temporizadorTurbo;
    private float velocidadExtraTurbo;
    private float temporizadorEstrella;
    private float temporizadorAturdido;
    private bool escudoActivo;

    private int direccionDerrape;
    private float tiempoDerrape;
    private float anguloInclinacionActual;
    private float anguloPitchActual;
    private float bonoVelocidadRegalos;
    private float multiplicadorCilindrada = 1f;
    private Vector3 posicionRenoBase;

    private void Awake()
    {
        controlador = GetComponent<CharacterController>();
        if (visualReno != null)
        {
            posicionRenoBase = visualReno.localPosition;
        }
        if (escudoVisual != null)
        {
            escudoVisual.SetActive(false);
        }
    }

    public void ConfigurarCilindrada(float multiplicador)
    {
        multiplicadorCilindrada = multiplicador;
    }

    public void SumarBonoRegalo()
    {
        bonoVelocidadRegalos = Mathf.Min(4.0f, bonoVelocidadRegalos + 0.35f);
    }

    public void ReiniciarParaCarrera(Vector3 posicion, Quaternion rotacion)
    {
        StopAllCoroutines();
        controlador.enabled = false;
        transform.position = posicion;
        transform.rotation = rotacion;
        controlador.enabled = true;

        VelocidadActual = 0f;
        velocidadVertical = 0f;
        temporizadorTurbo = 0f;
        velocidadExtraTurbo = 0f;
        temporizadorEstrella = 0f;
        temporizadorAturdido = 0f;
        escudoActivo = false;
        EstaDerrapando = false;
        direccionDerrape = 0;
        tiempoDerrape = 0f;
        NivelMiniTurbo = 0;
        bonoVelocidadRegalos = 0f;
        ItemActual = ItemBox.TipoPowerUp.Ninguno;
        RuletaActiva = false;

        if (escudoVisual != null) escudoVisual.SetActive(false);
        if (particulasTurbo != null) particulasTurbo.Stop();
        if (particulasDerrape != null) particulasDerrape.Stop();
        if (particulasEstrella != null) particulasEstrella.Stop();
        if (estelaIzquierda != null) estelaIzquierda.Clear();
        if (estelaDerecha != null) estelaDerecha.Clear();
        if (visualTrineo != null) visualTrineo.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        if (temporizadorTurbo > 0f) temporizadorTurbo -= Time.deltaTime;
        if (temporizadorEstrella > 0f)
        {
            temporizadorEstrella -= Time.deltaTime;
            if (temporizadorEstrella <= 0f && particulasEstrella != null)
            {
                particulasEstrella.Stop();
            }
        }
        if (temporizadorAturdido > 0f) temporizadorAturdido -= Time.deltaTime;

        if (!movimientoHabilitado)
        {
            VelocidadActual = Mathf.MoveTowards(VelocidadActual, 0f, frenado * Time.deltaTime);
            AplicarGravedadBasica();
            ActualizarEfectos(0f);
            if (AudioManager.Instance != null) AudioManager.Instance.ActualizarMotor(0f, false, false);
            return;
        }

        Keyboard teclado = Keyboard.current;
        if (teclado == null) return;

        float acelerarInput = 0f;
        if (teclado.wKey.isPressed || teclado.upArrowKey.isPressed) acelerarInput += 1f;
        if (teclado.sKey.isPressed || teclado.downArrowKey.isPressed) acelerarInput -= 1f;

        float giroInput = 0f;
        if (teclado.aKey.isPressed || teclado.leftArrowKey.isPressed) giroInput -= 1f;
        if (teclado.dKey.isPressed || teclado.rightArrowKey.isPressed) giroInput += 1f;

        bool espacioPresionado = teclado.spaceKey.wasPressedThisFrame;
        bool espacioMantenido = teclado.spaceKey.isPressed;
        bool usarObjeto = teclado.eKey.wasPressedThisFrame || teclado.leftShiftKey.wasPressedThisFrame || teclado.rightShiftKey.wasPressedThisFrame;

        if (usarObjeto)
        {
            UsarPowerUpActual();
        }

        // Velocidad maxima segun cilindrada, regalos, off-road y turbo
        bool sobrePista = TrackData.Instance == null || TrackData.Instance.EstaSobrePista(transform.position);
        float factorTerreno = (sobrePista || TieneTurboActivo) ? 1f : 0.72f;
        float velMax = (velocidad * multiplicadorCilindrada + bonoVelocidadRegalos) * factorTerreno;

        if (temporizadorEstrella > 0f)
        {
            velMax += 10f;
        }
        else if (temporizadorTurbo > 0f)
        {
            velMax += velocidadExtraTurbo;
        }

        if (temporizadorAturdido > 0f)
        {
            velMax *= 0.45f;
        }

        // Aceleracion / Freno / Reversa estilo Mario Kart
        if (acelerarInput > 0.01f)
        {
            float tasa = (temporizadorTurbo > 0f || temporizadorEstrella > 0f) ? aceleracion * 2.2f : aceleracion;
            VelocidadActual = Mathf.MoveTowards(VelocidadActual, velMax, tasa * Time.deltaTime);
        }
        else if (acelerarInput < -0.01f)
        {
            if (VelocidadActual > 0.5f)
            {
                VelocidadActual = Mathf.MoveTowards(VelocidadActual, 0f, frenado * Time.deltaTime);
            }
            else
            {
                VelocidadActual = Mathf.MoveTowards(VelocidadActual, -velocidadReversa, aceleracion * Time.deltaTime);
            }
        }
        else
        {
            VelocidadActual = Mathf.MoveTowards(VelocidadActual, 0f, 11f * Time.deltaTime);
        }

        if (temporizadorTurbo > 0f && VelocidadActual < velMax * 0.92f)
        {
            VelocidadActual = Mathf.Lerp(VelocidadActual, velMax, Time.deltaTime * 6f);
        }

        // Salto y Derrape estilo Mario Kart (Espacio)
        if (controlador.isGrounded)
        {
            if (velocidadVertical < 0f)
            {
                velocidadVertical = -4f;
            }

            if (espacioPresionado)
            {
                velocidadVertical = Mathf.Sqrt(fuerzaSalto * -2f * gravedad);
                if (Mathf.Abs(giroInput) > 0.1f && VelocidadActual > 9f)
                {
                    IniciarDerrape(giroInput > 0f ? 1 : -1);
                }
            }
            else if (espacioMantenido && !EstaDerrapando && Mathf.Abs(giroInput) > 0.1f && VelocidadActual > 10f)
            {
                IniciarDerrape(giroInput > 0f ? 1 : -1);
            }
        }

        if (EstaDerrapando)
        {
            if (!espacioMantenido || VelocidadActual < 6.5f)
            {
                FinalizarDerrape();
            }
            else
            {
                tiempoDerrape += Time.deltaTime;
                if (tiempoDerrape >= 2.0f) NivelMiniTurbo = 3;
                else if (tiempoDerrape >= 1.25f) NivelMiniTurbo = 2;
                else if (tiempoDerrape >= 0.55f) NivelMiniTurbo = 1;
                else NivelMiniTurbo = 0;
            }
        }

        // Giro del trineo (direccion normal o cerrada durante derrape)
        float direccionMarcha = VelocidadActual >= -0.1f ? 1f : -1f;
        float factorVelocidadGiro = Mathf.Clamp01(Mathf.Abs(VelocidadActual) / 4f + 0.3f);
        float giroFinal;

        if (EstaDerrapando)
        {
            // En derrape, el kart se cierra hacia la direccion del derrape y el jugador modula el angulo
            float modulacion = Mathf.Lerp(0.45f, 1.45f, (giroInput * direccionDerrape + 1f) * 0.5f);
            giroFinal = direccionDerrape * modulacion * velocidadRotacion * 1.15f;
        }
        else
        {
            giroFinal = giroInput * velocidadRotacion * factorVelocidadGiro * direccionMarcha;
        }

        transform.Rotate(0f, giroFinal * Time.deltaTime, 0f, Space.World);

        // Gravedad y desplazamiento con CharacterController
        velocidadVertical += gravedad * Time.deltaTime;

        Vector3 direccionMovimiento = transform.forward;
        if (EstaDerrapando)
        {
            // Deslizamiento lateral sutil durante el derrape
            direccionMovimiento = (transform.forward + transform.right * (-direccionDerrape * 0.16f)).normalized;
        }

        Vector3 vectorFinal = direccionMovimiento * VelocidadActual;
        vectorFinal.y = velocidadVertical;
        controlador.Move(vectorFinal * Time.deltaTime);

        // Resguardo contra caida fuera del mapa
        if (transform.position.y < -12f)
        {
            Vector3 rescate = TrackData.Instance != null ? TrackData.Instance.ObtenerWaypoint(0) + Vector3.up * 2f : new Vector3(-58f, 2f, 0f);
            controlador.enabled = false;
            transform.position = rescate;
            velocidadVertical = 0f;
            controlador.enabled = true;
        }

        ActualizarEfectos(giroInput);
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ActualizarMotor(VelocidadNormalizada, EstaDerrapando, true);
        }
    }

    private void AplicarGravedadBasica()
    {
        if (controlador.isGrounded)
        {
            velocidadVertical = -2f;
        }
        else
        {
            velocidadVertical += gravedad * Time.deltaTime;
        }
        controlador.Move(new Vector3(0f, velocidadVertical * Time.deltaTime, 0f));
    }

    private void IniciarDerrape(int lado)
    {
        EstaDerrapando = true;
        direccionDerrape = lado;
        tiempoDerrape = 0f;
        NivelMiniTurbo = 0;
    }

    private void FinalizarDerrape()
    {
        int nivelAlcanzado = NivelMiniTurbo;
        EstaDerrapando = false;
        direccionDerrape = 0;
        tiempoDerrape = 0f;
        NivelMiniTurbo = 0;

        if (particulasDerrape != null) particulasDerrape.Stop();

        if (nivelAlcanzado == 1) AplicarTurbo(0.85f, 6.5f);
        else if (nivelAlcanzado == 2) AplicarTurbo(1.35f, 9.0f);
        else if (nivelAlcanzado >= 3) AplicarTurbo(1.9f, 11.5f);
    }

    public void AplicarTurbo(float duracion, float extraVelocidad)
    {
        temporizadorTurbo = Mathf.Max(temporizadorTurbo, duracion);
        velocidadExtraTurbo = Mathf.Max(velocidadExtraTurbo, extraVelocidad);

        if (particulasTurbo != null)
        {
            particulasTurbo.Play();
        }
        if (AudioManager.Instance != null)
        {
            AudioManager.Instance.ReproducirTurbo();
        }

        CameraFollow cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null)
        {
            cam.ActivarSacudida(0.22f, 0.25f);
        }
    }

    public void OtorgarPowerUpAleatorio()
    {
        if (ItemActual != ItemBox.TipoPowerUp.Ninguno || RuletaActiva)
        {
            // Si ya tiene objeto, da un mini turbo instantaneo
            AplicarTurbo(0.8f, 6f);
            return;
        }

        StartCoroutine(CorrutinaRuletaObjeto());
    }

    private IEnumerator CorrutinaRuletaObjeto()
    {
        RuletaActiva = true;
        if (AudioManager.Instance != null) AudioManager.Instance.ReproducirObjeto();

        ItemBox.TipoPowerUp[] opciones = new ItemBox.TipoPowerUp[] {
            ItemBox.TipoPowerUp.TurboEstrella,
            ItemBox.TipoPowerUp.BolaDeNieve,
            ItemBox.TipoPowerUp.EscudoHielo
        };

        for (int i = 0; i < 8; i++)
        {
            ItemActual = opciones[i % opciones.Length];
            yield return new WaitForSeconds(0.08f);
        }

        ItemActual = opciones[Random.Range(0, opciones.Length)];
        RuletaActiva = false;
        if (AudioManager.Instance != null) AudioManager.Instance.ReproducirRegalo();
    }

    public void UsarPowerUpActual()
    {
        if (RuletaActiva || ItemActual == ItemBox.TipoPowerUp.Ninguno)
        {
            return;
        }

        ItemBox.TipoPowerUp usado = ItemActual;
        ItemActual = ItemBox.TipoPowerUp.Ninguno;

        switch (usado)
        {
            case ItemBox.TipoPowerUp.TurboEstrella:
                temporizadorEstrella = 4.2f;
                AplicarTurbo(4.2f, 11f);
                if (particulasEstrella != null) particulasEstrella.Play();
                break;

            case ItemBox.TipoPowerUp.BolaDeNieve:
                LanzarBolaDeNieve();
                break;

            case ItemBox.TipoPowerUp.EscudoHielo:
                escudoActivo = true;
                if (escudoVisual != null) escudoVisual.SetActive(true);
                if (AudioManager.Instance != null) AudioManager.Instance.ReproducirObjeto();
                break;
        }
    }

    public bool IntentarAbsorberGolpeConEscudo()
    {
        if (temporizadorEstrella > 0f)
        {
            return true;
        }

        if (escudoActivo)
        {
            escudoActivo = false;
            if (escudoVisual != null) escudoVisual.SetActive(false);
            if (AudioManager.Instance != null) AudioManager.Instance.ReproducirGolpe();
            return true;
        }

        return false;
    }

    public void AplicarAturdimiento(float duracion)
    {
        if (IntentarAbsorberGolpeConEscudo()) return;
        temporizadorAturdido = Mathf.Max(temporizadorAturdido, duracion);
        VelocidadActual *= 0.45f;
        CameraFollow cam = Camera.main != null ? Camera.main.GetComponent<CameraFollow>() : null;
        if (cam != null) cam.ActivarSacudida(0.35f, 0.35f);
    }

    private void LanzarBolaDeNieve()
    {
        GameObject bola = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        bola.name = "ProyectilBolaNieve";
        bola.transform.position = transform.position + transform.forward * 2.8f + Vector3.up * 0.9f;
        bola.transform.localScale = Vector3.one * 0.9f;

        SphereCollider sc = bola.GetComponent<SphereCollider>();
        if (sc != null) sc.isTrigger = true;

        Renderer r = bola.GetComponent<Renderer>();
        if (r != null && materialBolaNieve != null)
        {
            r.sharedMaterial = materialBolaNieve;
        }

        TrailRenderer tr = bola.AddComponent<TrailRenderer>();
        tr.time = 0.35f;
        tr.startWidth = 0.6f;
        tr.endWidth = 0.05f;
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh != null)
        {
            Material m = new Material(sh);
            m.SetColor("_BaseColor", new Color(0.55f, 0.95f, 1f, 0.85f));
            tr.material = m;
        }

        SnowballProjectile proj = bola.AddComponent<SnowballProjectile>();
        proj.Inicializar(gameObject, transform.forward);

        if (AudioManager.Instance != null) AudioManager.Instance.ReproducirBolaNieve();
    }

    private void ActualizarEfectos(float giroInput)
    {
        // Inclinacion y balanceo del trineo
        if (visualTrineo != null)
        {
            float rollObj = EstaDerrapando ? (-direccionDerrape * 16f) : (-giroInput * 10f * VelocidadNormalizada);
            float yawVisual = EstaDerrapando ? (direccionDerrape * 18f) : 0f;
            float pitchObj = !controlador.isGrounded ? Mathf.Clamp(-velocidadVertical * 1.4f, -15f, 15f) : (TieneTurboActivo ? -4.5f : 0f);

            anguloInclinacionActual = Mathf.Lerp(anguloInclinacionActual, rollObj, Time.deltaTime * 10f);
            anguloPitchActual = Mathf.Lerp(anguloPitchActual, pitchObj, Time.deltaTime * 8f);
            float spinAturdido = temporizadorAturdido > 0f ? Time.time * 540f : 0f;

            visualTrineo.localRotation = Quaternion.Euler(anguloPitchActual, yawVisual + spinAturdido, anguloInclinacionActual);
        }

        // Galope alegre del reno Rudolph al frente
        if (visualReno != null)
        {
            float bob = Mathf.Sin(Time.time * (8f + VelocidadNormalizada * 12f)) * 0.10f * VelocidadNormalizada;
            visualReno.localPosition = posicionRenoBase + new Vector3(0f, Mathf.Abs(bob), 0f);
        }

        // Chispas de derrape (Azul -> Naranja -> Morado)
        if (particulasDerrape != null)
        {
            if (EstaDerrapando && controlador.isGrounded)
            {
                if (!particulasDerrape.isPlaying) particulasDerrape.Play();
                ParticleSystem.MainModule mm = particulasDerrape.main;
                if (NivelMiniTurbo >= 3) mm.startColor = new Color(0.85f, 0.25f, 1f, 1f);
                else if (NivelMiniTurbo == 2) mm.startColor = new Color(1f, 0.55f, 0.08f, 1f);
                else if (NivelMiniTurbo == 1) mm.startColor = new Color(0.20f, 0.85f, 1f, 1f);
                else mm.startColor = new Color(0.92f, 0.96f, 1f, 0.9f);
            }
            else if (particulasDerrape.isPlaying)
            {
                particulasDerrape.Stop();
            }
        }

        // Particulas de turbo
        if (particulasTurbo != null)
        {
            if (TieneTurboActivo && !particulasTurbo.isPlaying) particulasTurbo.Play();
            else if (!TieneTurboActivo && particulasTurbo.isPlaying) particulasTurbo.Stop();
        }

        // Estelas en los patines sobre la nieve
        bool emitirEstela = controlador.isGrounded && Mathf.Abs(VelocidadActual) > 5f;
        if (estelaIzquierda != null) estelaIzquierda.emitting = emitirEstela;
        if (estelaDerecha != null) estelaDerecha.emitting = emitirEstela;
    }
}
