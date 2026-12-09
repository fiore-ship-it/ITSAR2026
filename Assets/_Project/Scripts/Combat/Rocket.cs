using System.Collections;
using UnityEngine;

public class Rocket : MonoBehaviour
{
    [SerializeField] private float lifetime = 3f;
    [SerializeField] private LayerMask damageMask;

    private Vector3 velocity;
    private float directDamage;
    private float splashRadius;
    private float splashDamage;
    private bool exploded;

    private float explosionTimer;
    private LineRenderer shockwave;
    private LineRenderer innerShockwave;
    private Light explosionLight;
    private GameObject flashCore;

    public void Launch(Vector3 newVelocity, float newDirectDamage, float newSplashRadius, float newSplashDamage)
    {
        velocity = newVelocity;
        directDamage = newDirectDamage;
        splashRadius = newSplashRadius;
        splashDamage = newSplashDamage;

        transform.rotation = Quaternion.LookRotation(newVelocity);

        Destroy(gameObject, lifetime);
    }

    private void Update()
    {
        if (!exploded)
        {
            transform.position += velocity * Time.deltaTime;
            return;
        }

        explosionTimer += Time.deltaTime;
        float progress = Mathf.Clamp01(explosionTimer / 0.35f);

        if (flashCore != null)
        {
            float coreProgress = Mathf.Clamp01(explosionTimer / 0.12f);
            float scale = Mathf.Lerp(splashRadius * 0.8f, 0f, coreProgress);
            flashCore.transform.localScale = Vector3.one * scale;
            if (coreProgress >= 1f) Destroy(flashCore);
        }

        if (shockwave != null)
        {
            shockwave.transform.localScale = Vector3.one * Mathf.Lerp(0.1f, splashRadius, progress);
            shockwave.startWidth = shockwave.endWidth = Mathf.Lerp(0.35f, 0.02f, progress);

            Color ringColor = Color.Lerp(Color.yellow, new Color(1f, 0.2f, 0f), progress);
            ringColor.a = 1f - progress;
            shockwave.startColor = shockwave.endColor = ringColor;
        }

        if (innerShockwave != null)
        {
            float innerProgress = Mathf.Clamp01(explosionTimer / 0.22f);
            innerShockwave.transform.localScale = Vector3.one * Mathf.Lerp(0.05f, splashRadius * 0.65f, innerProgress);
            innerShockwave.startWidth = innerShockwave.endWidth = Mathf.Lerp(0.25f, 0.01f, innerProgress);

            Color innerColor = Color.Lerp(Color.white, Color.yellow, innerProgress);
            innerColor.a = 1f - innerProgress;
            innerShockwave.startColor = innerShockwave.endColor = innerColor;
        }

        if (explosionLight != null)
        {
            explosionLight.intensity = Mathf.Lerp(10f, 0f, progress);
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (exploded) return;
        exploded = true;

        Health directHit = null;
        if ((damageMask.value & (1 << other.gameObject.layer)) != 0)
        {
            directHit = other.GetComponentInParent<Health>();
            if (directHit != null && !directHit.IsDead)
            {
                directHit.TakeDamage(directDamage);
            }
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, splashRadius, damageMask);
        foreach (Collider hit in hits)
        {
            Health health = hit.GetComponentInParent<Health>();
            if (health != null && !health.IsDead && health != directHit)
            {
                health.TakeDamage(splashDamage);
            }
        }

        foreach (Renderer r in GetComponentsInChildren<Renderer>())
        {
            r.enabled = false;
        }

        CreateExplosion();
        StartCoroutine(ShakeCamera(0.18f, 0.14f));

        Destroy(gameObject, 1.2f);
    }

    private void CreateExplosion()
    {
        Material defaultMat = new Material(Shader.Find("Sprites/Default"));

        flashCore = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(flashCore.GetComponent<Collider>());
        flashCore.transform.SetParent(transform, false);
        Material coreMat = new Material(Shader.Find("Sprites/Default"));
        coreMat.color = new Color(1f, 0.95f, 0.7f, 0.95f);
        flashCore.GetComponent<Renderer>().material = coreMat;

        SpawnParticles("Fire", 22, 0.35f, splashRadius * 1.3f, 1.2f, 0f, new Color(1f, 0.55f, 0.05f), defaultMat);
        SpawnParticles("Smoke", 12, 0.9f, splashRadius * 0.5f, 1.5f, -0.35f, new Color(0.2f, 0.2f, 0.2f, 0.7f), defaultMat);
        SpawnParticles("Sparks", 35, 0.55f, splashRadius * 4.2f, 0.15f, 1.2f, Color.yellow, defaultMat);

        shockwave = CreateRing("Shockwave", defaultMat);
        innerShockwave = CreateRing("InnerShockwave", defaultMat);

        GameObject lightObj = new GameObject("ExplosionLight");
        lightObj.transform.SetParent(transform, false);
        lightObj.transform.localPosition = Vector3.up * 0.5f;
        explosionLight = lightObj.AddComponent<Light>();
        explosionLight.type = LightType.Point;
        explosionLight.color = new Color(1f, 0.6f, 0.15f);
        explosionLight.range = splashRadius * 3.5f;
    }

    private LineRenderer CreateRing(string ringName, Material mat)
    {
        GameObject ringObj = new GameObject(ringName);
        ringObj.transform.SetParent(transform, false);
        LineRenderer ring = ringObj.AddComponent<LineRenderer>();
        ring.useWorldSpace = false;
        ring.loop = true;
        ring.material = mat;
        ring.positionCount = 36;
        for (int i = 0; i < 36; i++)
        {
            float angle = i * Mathf.PI * 2f / 36f;
            ring.SetPosition(i, new Vector3(Mathf.Cos(angle), 0.15f, Mathf.Sin(angle)));
        }
        return ring;
    }

    private IEnumerator ShakeCamera(float duration, float magnitude)
    {
        Camera cam = Camera.main;
        if (cam == null) yield break;

        Vector3 originalPos = cam.transform.localPosition;
        float timer = 0f;

        while (timer < duration)
        {
            timer += Time.deltaTime;
            float damping = 1f - (timer / duration);
            float x = Random.Range(-1f, 1f) * magnitude * damping;
            float y = Random.Range(-1f, 1f) * magnitude * damping;
            cam.transform.localPosition = originalPos + new Vector3(x, y, 0f);
            yield return null;
        }

        cam.transform.localPosition = originalPos;
    }

    private void SpawnParticles(string name, int count, float life, float speed, float size, float gravity, Color color, Material mat)
    {
        GameObject obj = new GameObject(name);
        obj.transform.SetParent(transform, false);

        ParticleSystem ps = obj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.startColor = color;
        main.startLifetime = life;
        main.startSpeed = speed;
        main.startSize = size;
        main.gravityModifier = gravity;
        main.loop = false;

        var emission = ps.emission;
        emission.rateOverTime = 0;
        emission.SetBursts(new ParticleSystem.Burst[] { new ParticleSystem.Burst(0f, (short)count) });

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.25f;

        obj.GetComponent<ParticleSystemRenderer>().material = mat;
    }
}