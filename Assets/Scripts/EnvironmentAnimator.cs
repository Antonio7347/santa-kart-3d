using UnityEngine;

public class EnvironmentAnimator : MonoBehaviour
{
    [Header("Aurora Boreal")]
    public Transform[] auroras;
    public float velocidadOnda = 0.45f;
    public float amplitudMovimiento = 3.5f;

    private Vector3[] posicionesBase;

    private void Start()
    {
        if (auroras != null && auroras.Length > 0)
        {
            posicionesBase = new Vector3[auroras.Length];
            for (int i = 0; i < auroras.Length; i++)
            {
                if (auroras[i] != null) posicionesBase[i] = auroras[i].position;
            }
        }
    }

    private void Update()
    {
        if (auroras == null || posicionesBase == null) return;

        float t = Time.unscaledTime * velocidadOnda;
        for (int i = 0; i < auroras.Length; i++)
        {
            if (auroras[i] == null) continue;
            float fase = i * 1.7f;
            Vector3 p = posicionesBase[i];
            p.x += Mathf.Sin(t + fase) * amplitudMovimiento;
            p.y += Mathf.Cos(t * 0.8f + fase) * (amplitudMovimiento * 0.4f);
            auroras[i].position = p;
        }
    }
}
