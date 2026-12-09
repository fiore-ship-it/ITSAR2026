using System.Collections.Generic; // Hashset
using UnityEngine;

/// <summary>
/// Arma fulmine: fa cadere un fulmine dal cielo sul bersaglio più vicino con danno pieno,
/// danneggia per metà danno i nemici entro 2 metri, mostra un cerchio giallo a terra
/// e fa tremare la camera all'impatto.
/// </summary>
public class LightningWeapon : Weapon
{
    [Header("Impostazioni Fulmine")]
    [SerializeField, Tooltip("Raggio dell'esplosione elettrica attorno al nemico colpito")]
    private float splashRadius = 2f; // Raggio 2m

    [SerializeField, Range(0f, 1f), Tooltip("Moltiplicatore danno per i nemici vicini (0.5 = metà danno)")] // Slider 0-1
    private float splashDamageMultiplier = 0.5f; // Metà danno

    [SerializeField, Tooltip("Layer dei nemici da colpire ad area")]
    private LayerMask enemyMask; // Layer nemici

    [Header("Effetto Visivo - Fulmine dal Cielo")]
    [SerializeField] private LineRenderer boltRenderer; // Linea fulmine
    [SerializeField, Tooltip("Altezza nel cielo (in metri) da cui cade il fulmine")] // Tooltip altezza
    private float skyHeight = 12f; // Altezza cielo
    [SerializeField, Tooltip("Leggera inclinazione casuale del fulmine nel cielo")] // Tooltip inclinazione
    private float skyHorizontalOffset = 1.5f; // Scostamento cielo
    [SerializeField] private float boltDuration = 0.14f; // Durata lampo
    [SerializeField, Tooltip("Numero di segmenti del fulmine")] private int boltSegments = 8; // Pezzi fulmine
    [SerializeField, Tooltip("Quanto oscilla a zig-zag il fulmine")] private float jaggedness = 0.35f; // Ampiezza zig-zag
    [SerializeField] private float boltWidth = 0.35f; // Spessore fulmine
    [SerializeField] private Color boltColor = new Color(0.85f, 0.65f, 0.05f, 1f); // Colore giallo

    [Header("Effetto Visivo - Cerchio a Terra (2m)")] // Titolo cerchio
    [SerializeField, Tooltip("LineRenderer che disegna il cerchio a terra intorno al nemico")] // Tooltip cerchio
    private LineRenderer splashCircleRenderer; // Linea cerchio
    [SerializeField] private float circleDuration = 0.25f; // Durata cerchio
    [SerializeField] private float circleWidth = 0.1f; // Spessore cerchio
    [SerializeField] private int circleSegments = 36; // Lati cerchio
    [SerializeField, Tooltip("Leggero rialzo da terra per evitare compenetrazioni col pavimento")] // Tooltip rialzo
    private float groundOffset = 0.05f; // Rialzo terra

    [Header("Camera Shake")] // Titolo shake
    [SerializeField, Tooltip("Attiva o disattiva la scossa della camera")] // Tooltip attivazione
    private bool useCameraShake = true; // Interruttore shake
    [SerializeField, Tooltip("Intensità della scossa quando cade il fulmine")] // Tooltip intensità
    private float shakeMagnitude = 0.2f; // Intensità shake
    [SerializeField, Tooltip("Durata della scossa in secondi")] // Tooltip durata
    private float shakeDuration = 0.12f; // Durata shake

    private float boltTimeLeft; // Timer fulmine
    private float circleTimeLeft; // Timer cerchio
    private readonly HashSet<Health> hitTargets = new HashSet<Health>(); // Lista anti-doppioni

    protected override void Awake() // Inizializzazione avvio
    { // Inizio Awake
        base.Awake(); // Awake padre

        if (boltRenderer != null) // Se assegnato
        { // Inizio blocco
            boltRenderer.enabled = false; // Nasconde fulmine
            boltRenderer.useWorldSpace = true; // Coordinate mondo
            boltRenderer.startWidth = boltWidth; // Larghezza inizio
            boltRenderer.endWidth = boltWidth * 0.7f; // Punta sottile
            boltRenderer.startColor = boltColor; // Colore inizio
            boltRenderer.endColor = boltColor; // Colore fine
        } // Fine blocco

        if (splashCircleRenderer != null) // Se assegnato
        { // Inizio blocco
            splashCircleRenderer.enabled = false; // Nasconde cerchio
            splashCircleRenderer.loop = true; // Chiude anello
            splashCircleRenderer.useWorldSpace = true; // Coordinate mondo
            splashCircleRenderer.startWidth = circleWidth; // Larghezza inizio
            splashCircleRenderer.endWidth = circleWidth; // Larghezza fine
            splashCircleRenderer.startColor = boltColor; // Colore inizio
            splashCircleRenderer.endColor = boltColor; // Colore fine
        } // Fine blocco
    } // Fine Awake

    protected override void Update() // Ogni frame
    { // Inizio Update
        base.Update(); // Update padre

        if (boltRenderer != null && boltRenderer.enabled) // Fulmine acceso
        { // Inizio blocco
            boltTimeLeft -= Time.deltaTime; // Scala tempo
            if (boltTimeLeft <= 0f) // Tempo scaduto
            { // Inizio blocco
                boltRenderer.enabled = false; // Spegne fulmine
            } // Fine blocco
        } // Fine blocco

        if (splashCircleRenderer != null && splashCircleRenderer.enabled) // Cerchio acceso
        { // Inizio blocco
            circleTimeLeft -= Time.deltaTime; // Scala tempo
            if (circleTimeLeft <= 0f) // Tempo scaduto
            { // Inizio blocco
                splashCircleRenderer.enabled = false; // Spegne cerchio
            } // Fine blocco
        } // Fine blocco
    } // Fine Update

    protected override void Fire() // Esegue sparo
    { // Inizio Fire
        Health primaryTarget = targeter.CurrentTarget; // Nemico vicino
        if (primaryTarget == null || primaryTarget.IsDead) return; // Controllo validità

        Vector3 impactCenter = primaryTarget.transform.position; // Posizione impatto

        // 1. Danno pieno al nemico più vicino
        primaryTarget.TakeDamage(damage); // Danno pieno

        // 2. Danno dimezzato ai nemici entro 2 metri dal nemico colpito
        ApplySplashDamage(impactCenter, primaryTarget); // Danno area

        // 3. Effetti visivi: fulmine dal cielo + cerchio giallo a terra di 2 metri
        DrawLightningFromSky(impactCenter); // Disegna fulmine
        DrawSplashCircle(impactCenter); // Disegna cerchio

        // 4. Scossa della camera (solo se il fulmine ha colpito davvero un bersaglio)
        if (useCameraShake) // Se attivo
        { // Inizio blocco
            CameraShake.Shake(shakeMagnitude, shakeDuration); // Camera shake
        } // Fine blocco
    } // Fine Fire

    private void ApplySplashDamage(Vector3 center, Health primaryTarget) // Colpisce vicini
    { // Inizio metodo
        hitTargets.Clear(); // Svuota lista
        hitTargets.Add(primaryTarget); // Esclude primario

        Collider[] hits = Physics.OverlapSphere(center, splashRadius, enemyMask, QueryTriggerInteraction.Collide); // Sfera 2m
        float splashDamage = damage * splashDamageMultiplier; // Calcola metà

        foreach (Collider hit in hits) // Scorre colpiti
        { // Inizio ciclo
            Health health = hit.GetComponentInParent<Health>(); // Trova vita
            if (health == null || health.IsDead) continue; // Salta invalidi

            if (hitTargets.Add(health)) // Se nuovo
            { // Inizio blocco
                health.TakeDamage(splashDamage); // Infligge danno
            } // Fine blocco
        } // Fine ciclo
    } // Fine metodo

    private void DrawLightningFromSky(Vector3 impactPoint) // Saetta cielo
    { // Inizio metodo
        if (boltRenderer == null) return; // Controllo sicurezza

        // Calcola un punto in alto nel cielo sopra il nemico, leggermente inclinato a caso
        Vector2 randomXZ = Random.insideUnitCircle * skyHorizontalOffset; // Offset casuale
        Vector3 skyStartPoint = impactPoint + new Vector3(randomXZ.x, skyHeight, randomXZ.y); // Punto cielo

        int pointCount = Mathf.Max(2, boltSegments + 1); // Totale vertici
        boltRenderer.positionCount = pointCount; // Imposta vertici

        boltRenderer.SetPosition(0, skyStartPoint); // Vertice cielo
        boltRenderer.SetPosition(pointCount - 1, impactPoint); // Vertice nemico

        for (int i = 1; i < pointCount - 1; i++) // Vertici intermedi
        { // Inizio ciclo
            float t = (float)i / (pointCount - 1); // Frazione percorso
            Vector3 point = Vector3.Lerp(skyStartPoint, impactPoint, t); // Punto linea
            point += Random.insideUnitSphere * jaggedness; // Spostamento casuale
            boltRenderer.SetPosition(i, point); // Assegna vertice
        } // Fine ciclo

        boltRenderer.enabled = true; // Mostra fulmine
        boltTimeLeft = boltDuration; // Avvia timer
    } // Fine metodo

    private void DrawSplashCircle(Vector3 center) // Cerchio terra
    { // Inizio metodo
        if (splashCircleRenderer == null) return; // Controllo sicurezza

        int segments = Mathf.Max(12, circleSegments); // Numero lati
        splashCircleRenderer.positionCount = segments; // Imposta vertici

        float angleStep = 360f / segments; // Gradi spicchio
        Vector3 groundCenter = new Vector3(center.x, center.y + groundOffset, center.z); // Centro rialzato

        for (int i = 0; i < segments; i++) // Giro completo
        { // Inizio ciclo
            float angleRad = Mathf.Deg2Rad * (i * angleStep); // Angolo radianti
            float x = Mathf.Cos(angleRad) * splashRadius; // Coordinata X
            float z = Mathf.Sin(angleRad) * splashRadius; // Coordinata Z

            splashCircleRenderer.SetPosition(i, groundCenter + new Vector3(x, 0f, z)); // Posiziona vertice
        } // Fine ciclo

        splashCircleRenderer.enabled = true; // Mostra cerchio
        circleTimeLeft = circleDuration; // Avvia timer
    } // Fine metodo

    private void OnDrawGizmosSelected() // Gizmo Editor
    { // Inizio metodo
        if (targeter != null && targeter.CurrentTarget != null) // Bersaglio presente
        { // Inizio blocco
            Gizmos.color = new Color(0.85f, 0.65f, 0.05f, 0.6f); // Colore gizmo
            Gizmos.DrawWireSphere(targeter.CurrentTarget.transform.position, splashRadius); // Sfera debug
        } // Fine blocco
    } // Fine metodo
} // Fine classe