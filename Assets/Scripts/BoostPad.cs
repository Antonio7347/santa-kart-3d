using UnityEngine;

public class BoostPad : MonoBehaviour
{
    [Header("Configuracion de Turbo")]
    public float duracionTurbo = 1.6f;
    public float velocidadExtra = 11f;
    public float velocidadScrollUV = 2.4f;

    private Renderer rend;
    private MaterialPropertyBlock propBlock;
    private float offsetV;

    private void Awake()
    {
        rend = GetComponent<Renderer>();
        propBlock = new MaterialPropertyBlock();
    }

    private void Update()
    {
        if (rend != null)
        {
            offsetV -= velocidadScrollUV * Time.deltaTime;
            rend.GetPropertyBlock(propBlock);
            propBlock.SetVector("_BaseMap_ST", new Vector4(1f, 1f, 0f, offsetV));
            rend.SetPropertyBlock(propBlock);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        PlayerMovement pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null)
        {
            pm.AplicarTurbo(duracionTurbo, velocidadExtra);
            return;
        }

        KartRivalAI rival = other.GetComponentInParent<KartRivalAI>();
        if (rival != null)
        {
            rival.AplicarTurboRival(duracionTurbo * 0.85f, velocidadExtra * 0.7f);
        }
    }
}
