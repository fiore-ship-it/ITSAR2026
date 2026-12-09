using System.Net.Sockets;
using UnityEngine;

/// <summary>
/// Spara un razzo che all'impatto danneggia anche i nemici vicini (danno ridotto).
/// Come ProjectileWeapon, ma il proiettile è un Rocket e porta con sé i dati dell'esplosione.
/// </summary>
public class Bazooka : Weapon
{
    [SerializeField] private Rocket rocketPrefab;
    [SerializeField, Tooltip("Se vuoto parte da sopra l'oggetto")] private Transform muzzle;
    [SerializeField] private float rocketSpeed = 12f;
    [SerializeField, Tooltip("Raggio dell'esplosione in metri")] private float splashRadius = 2f;
    [SerializeField, Range(0f, 1f), Tooltip("Frazione del danno inflitta dall'esplosione")] private float splashDamageMultiplier = 0.5f;
    [SerializeField, Tooltip("Scrive messaggi nella Console per il testing")] private bool debugLogs = true;

    protected override void Awake()
    {
        base.Awake();

        // Controlli di configurazione: gli errori più comuni si scoprono subito
        if (targeter == null)
        {
            Debug.LogError("[Bazooka] Nessun AutoTargeter trovato sull'oggetto o sui genitori.", this);
        }
        if (rocketPrefab == null)
        {
            Debug.LogError("[Bazooka] Rocket Prefab non assegnato nell'Inspector.", this);
        }
    }

    protected override void Fire()
    {
        if (rocketPrefab == null) return;

        Vector3 origin = muzzle != null ? muzzle.position : transform.position + Vector3.up;
        Vector3 direction = (targeter.TargetPoint - origin).normalized;

        Rocket rocket = Instantiate(rocketPrefab, origin, Quaternion.LookRotation(direction));
        rocket.Launch(direction * rocketSpeed, damage, splashRadius, damage * splashDamageMultiplier);

        if (debugLogs)
        {
            Debug.Log($"[Bazooka] Razzo sparato verso {targeter.CurrentTarget.name} | danno diretto {damage} | danno esplosione {damage * splashDamageMultiplier} | raggio {splashRadius} m", this);
        }
    }

}