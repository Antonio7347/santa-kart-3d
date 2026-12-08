using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class RaceCheckpoint : MonoBehaviour
{
    public int indiceCheckpoint;
    public bool esLineaDeMeta;

    private void Awake()
    {
        BoxCollider bc = GetComponent<BoxCollider>();
        if (bc != null) bc.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (GameManager.Instance == null) return;

        PlayerMovement pm = other.GetComponentInParent<PlayerMovement>();
        if (pm != null)
        {
            GameManager.Instance.RegistrarPasoCheckpointJugador(indiceCheckpoint, esLineaDeMeta);
            return;
        }

        KartRivalAI rival = other.GetComponentInParent<KartRivalAI>();
        if (rival != null)
        {
            rival.RegistrarPasoCheckpoint(indiceCheckpoint, esLineaDeMeta);
        }
    }
}
