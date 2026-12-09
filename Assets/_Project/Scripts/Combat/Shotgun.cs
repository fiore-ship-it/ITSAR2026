

using UnityEngine;
public class Shotgun : Weapon


{
 
    
    [SerializeField, Tooltip("Prefab con lo script Projectile")]
    private Projectile projectilePrefab;

    [SerializeField, Tooltip("Proiettili per sparo")]
    private int pelletCount = 2;

     
    [SerializeField, Tooltip("Angolo massimo di dispersione (gradi)")]
    private float maxSpreadAngle = 25f;  // scritto così unity lo prende come "25 gradi sia in negativo che in positivo partendo da un punto 0"
                                         //si può anche scrivere anche come 
                                         //[SerializeField] private float minAngle = -25f;
                                         //[SerializeField] private float maxAngle = 25f;     ->> questo è più utile se i valori sono diversi (magari 10 e 30) 



    [SerializeField, Tooltip("Velocità del proiettile (unità al secondo)")]
    private float projectileSpeed = 15f;

    
    [SerializeField, Tooltip("Facoltativo: punto di uscita dei proiettili")]
    private Transform muzzle;

    [SerializeField, Tooltip("Altezza di partenza se muzzle è vuoto")]
    private float fallbackHeight = 1f;

    [Header("Debug")]
    [SerializeField, Tooltip("Mostra messaggi in Console e linee nella Scene view")]
    private bool showDebug = true;

    [SerializeField, Tooltip("Durata delle linee di debug")]
    private float debugLineDuration = 1f;

    protected override void Fire()
    {
        
        if (projectilePrefab == null)
        {
            Debug.LogError("[Shotgun] Projectile Prefab non assegnato nell'Inspector!", this);
            return;
        }
                                                                           //   si può scrivere anche così 
        Vector3 origin = muzzle != null ?                                  //   Vector3 origin;           
            muzzle.position                                                //   if (muzzle != null)
            : transform.position + Vector3.up * fallbackHeight;            //   { origin = muzzle.position;   }
                                                                           //   else 
                                                                           //   { origin = transform.position + Vector3.up * fallbackHeight;   }


        Vector3 centralDirection = (targeter.TargetPoint - origin).normalized;

        
        if (showDebug)
        {
            
            Debug.Log($"[Shotgun] SPARO! Bersaglio: {targeter.CurrentTarget.name} | Proiettili: {pelletCount} | Danno ciascuno: {damage}", this);
            Debug.DrawRay(origin, centralDirection * 8f, Color.green, debugLineDuration);
        }

        CameraShake.Shake(0.25f, 0.2f);

        for (int i = 0; i < pelletCount; i++)
        {
           
            SpawnPellet(origin, centralDirection, i);
        }
    }

   
    private void SpawnPellet(Vector3 origin, Vector3 centralDirection, int index)
    {
        
        float randomAngle = Random.Range(-maxSpreadAngle, maxSpreadAngle);

       
        Vector3 finalDirection =
            Quaternion.Euler(0f, randomAngle, 0f) * centralDirection;

       
        Projectile pellet = Instantiate(projectilePrefab, origin, Quaternion.identity);

        
        pellet.Launch(finalDirection * projectileSpeed, damage);

        
        if (showDebug)
        {
            
            Debug.Log($"[Shotgun] Proiettile {index + 1}: angolo {randomAngle.ToString("F1")}°", this);

            
            Debug.DrawRay(origin, finalDirection * 8f, Color.red, debugLineDuration);
        }
    }
}

