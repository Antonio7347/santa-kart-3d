using UnityEngine;

public class TrackData : MonoBehaviour
{
    public static TrackData Instance { get; private set; }

    [Header("Waypoints Ordenados del Circuito")]
    public Transform[] waypoints;

    [Header("Ancho de Pista (Mitad)")]
    public float mediaAnchuraPista = 8.5f;

    [Header("Limites del Mundo para Minimapa")]
    public Vector2 minMundo = new Vector2(-78f, -78f);
    public Vector2 maxMundo = new Vector2(78f, 78f);

    private void Awake()
    {
        Instance = this;
    }

    public int CantidadWaypoints => waypoints != null ? waypoints.Length : 0;

    public Vector3 ObtenerWaypoint(int indice)
    {
        if (waypoints == null || waypoints.Length == 0) return Vector3.zero;
        int idx = ((indice % waypoints.Length) + waypoints.Length) % waypoints.Length;
        return waypoints[idx].position;
    }

    public float CalcularProgresoEnVuelta(Vector3 posicionMundo, out float distanciaAlCentro)
    {
        distanciaAlCentro = 0f;
        if (waypoints == null || waypoints.Length < 2) return 0f;

        int mejorIndice = 0;
        float mejorDistSq = float.MaxValue;
        float mejorT = 0f;

        for (int i = 0; i < waypoints.Length; i++)
        {
            Vector3 a = waypoints[i].position;
            Vector3 b = waypoints[(i + 1) % waypoints.Length].position;
            Vector3 ab = b - a;
            ab.y = 0f;
            float lenSq = ab.sqrMagnitude;
            if (lenSq < 0.001f) continue;

            Vector3 ap = posicionMundo - a;
            ap.y = 0f;
            float t = Mathf.Clamp01(Vector3.Dot(ap, ab) / lenSq);
            Vector3 proj = a + ab * t;
            Vector3 diff = posicionMundo - proj;
            diff.y = 0f;
            float dSq = diff.sqrMagnitude;

            if (dSq < mejorDistSq)
            {
                mejorDistSq = dSq;
                mejorIndice = i;
                mejorT = t;
            }
        }

        distanciaAlCentro = Mathf.Sqrt(mejorDistSq);
        return (mejorIndice + mejorT) / waypoints.Length;
    }

    public bool EstaSobrePista(Vector3 posicionMundo)
    {
        float dist;
        CalcularProgresoEnVuelta(posicionMundo, out dist);
        return dist <= mediaAnchuraPista;
    }

    public Vector2 MundoAMinimapaNormalizado(Vector3 posicionMundo)
    {
        float nx = Mathf.InverseLerp(minMundo.x, maxMundo.x, posicionMundo.x);
        float ny = Mathf.InverseLerp(minMundo.y, maxMundo.y, posicionMundo.z);
        return new Vector2(Mathf.Clamp01(nx), Mathf.Clamp01(ny));
    }
}
