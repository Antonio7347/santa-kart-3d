using UnityEngine;
using UnityEngine.AI;

[RequireComponent(typeof(NavMeshAgent))]
public class EnemyAI : MonoBehaviour
{
    public enum EstadoEnemigo
    {
        Patrullar,
        Perseguir,
        Atacar,
        Regresar
    }

    [Header("Referencias")]
    public Transform jugador;
    public Transform[] puntosPatrulla;

    [Header("Rangos de Deteccion y Combate")]
    public float rangoDeteccion = 10f;
    public float rangoPerdida = 15f;
    public float rangoAtaque = 2.2f;

    [Header("Velocidades")]
    public float velocidadPatrulla = 4f;
    public float velocidadPersecucion = 7.5f;

    [Header("Combate")]
    public int danio = 1;
    public float tiempoEntreAtaques = 2f;

    [Header("Estado Actual (Solo Lectura)")]
    [SerializeField] private EstadoEnemigo estadoActual = EstadoEnemigo.Patrullar;

    public EstadoEnemigo EstadoActual => estadoActual;

    private NavMeshAgent agente;
    private PlayerStats estadisticasJugador;
    private int indicePatrullaActual;
    private float temporizadorAtaque;

    private void Awake()
    {
        agente = GetComponent<NavMeshAgent>();
    }

    private void Start()
    {
        if (jugador == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) jugador = playerObj.transform;
        }

        if (jugador != null)
        {
            estadisticasJugador = jugador.GetComponent<PlayerStats>();
        }

        estadoActual = EstadoEnemigo.Patrullar;
        agente.speed = velocidadPatrulla;
        Debug.Log("Estado enemigo: " + estadoActual);
        IrAlPuntoPatrullaActual();
    }

    private void Update()
    {
        if (GameManager.Instance != null && !GameManager.Instance.EstaCorriendo)
        {
            if (agente.isOnNavMesh) agente.isStopped = true;
            return;
        }

        if (!agente.isOnNavMesh) return;

        if (agente.isStopped && estadoActual != EstadoEnemigo.Atacar)
        {
            agente.isStopped = false;
            if (estadoActual == EstadoEnemigo.Patrullar || estadoActual == EstadoEnemigo.Regresar)
            {
                IrAlPuntoPatrullaActual();
            }
        }

        if (temporizadorAtaque > 0f)
        {
            temporizadorAtaque -= Time.deltaTime;
        }

        float distancia = CalcularDistanciaAlJugador();

        switch (estadoActual)
        {
            case EstadoEnemigo.Patrullar:
                ActualizarPatrullar(distancia);
                break;
            case EstadoEnemigo.Perseguir:
                ActualizarPerseguir(distancia);
                break;
            case EstadoEnemigo.Atacar:
                ActualizarAtacar(distancia);
                break;
            case EstadoEnemigo.Regresar:
                ActualizarRegresar(distancia);
                break;
        }
    }

    private void ActualizarPatrullar(float distancia)
    {
        if (jugador != null && distancia <= rangoDeteccion)
        {
            CambiarEstado(EstadoEnemigo.Perseguir);
            return;
        }

        if (puntosPatrulla == null || puntosPatrulla.Length == 0) return;

        if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.35f)
        {
            indicePatrullaActual = (indicePatrullaActual + 1) % puntosPatrulla.Length;
            IrAlPuntoPatrullaActual();
        }
    }

    private void ActualizarPerseguir(float distancia)
    {
        if (jugador == null || distancia > rangoPerdida)
        {
            CambiarEstado(EstadoEnemigo.Regresar);
            return;
        }

        if (distancia <= rangoAtaque)
        {
            CambiarEstado(EstadoEnemigo.Atacar);
            return;
        }

        agente.isStopped = false;
        agente.speed = velocidadPersecucion;
        agente.SetDestination(jugador.position);
    }

    private void ActualizarAtacar(float distancia)
    {
        if (jugador == null || distancia > rangoPerdida)
        {
            CambiarEstado(EstadoEnemigo.Regresar);
            return;
        }

        if (distancia > rangoAtaque)
        {
            CambiarEstado(EstadoEnemigo.Perseguir);
            return;
        }

        agente.isStopped = true;

        Vector3 direccion = jugador.position - transform.position;
        direccion.y = 0f;
        if (direccion.sqrMagnitude > 0.001f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(direccion), 8f * Time.deltaTime);
        }

        if (temporizadorAtaque <= 0f)
        {
            if (estadisticasJugador != null)
            {
                estadisticasJugador.RecibirDanio(danio);
            }
            temporizadorAtaque = tiempoEntreAtaques;
        }
    }

    private void ActualizarRegresar(float distancia)
    {
        if (jugador != null && distancia <= rangoDeteccion)
        {
            CambiarEstado(EstadoEnemigo.Perseguir);
            return;
        }

        if (puntosPatrulla == null || puntosPatrulla.Length == 0)
        {
            CambiarEstado(EstadoEnemigo.Patrullar);
            return;
        }

        if (!agente.pathPending && agente.remainingDistance <= agente.stoppingDistance + 0.35f)
        {
            CambiarEstado(EstadoEnemigo.Patrullar);
        }
    }

    private void CambiarEstado(EstadoEnemigo nuevoEstado)
    {
        if (estadoActual == nuevoEstado) return;
        estadoActual = nuevoEstado;
        Debug.Log("Estado enemigo: " + estadoActual);

        switch (estadoActual)
        {
            case EstadoEnemigo.Patrullar:
                agente.isStopped = false;
                agente.speed = velocidadPatrulla;
                IrAlPuntoPatrullaActual();
                break;
            case EstadoEnemigo.Perseguir:
                agente.isStopped = false;
                agente.speed = velocidadPersecucion;
                if (jugador != null && agente.isOnNavMesh) agente.SetDestination(jugador.position);
                break;
            case EstadoEnemigo.Atacar:
                agente.isStopped = true;
                break;
            case EstadoEnemigo.Regresar:
                agente.isStopped = false;
                agente.speed = velocidadPatrulla;
                IrAlPuntoPatrullaActual();
                break;
        }
    }

    private void IrAlPuntoPatrullaActual()
    {
        if (!agente.isOnNavMesh || puntosPatrulla == null || puntosPatrulla.Length == 0) return;
        Transform objetivoPatrulla = puntosPatrulla[indicePatrullaActual];
        if (objetivoPatrulla != null) agente.SetDestination(objetivoPatrulla.position);
    }

    private float CalcularDistanciaAlJugador()
    {
        if (jugador == null) return float.MaxValue;
        return Vector3.Distance(transform.position, jugador.position + Vector3.up * 0.8f);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, rangoDeteccion);
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireSphere(transform.position, rangoPerdida);
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, rangoAtaque);
    }
}
