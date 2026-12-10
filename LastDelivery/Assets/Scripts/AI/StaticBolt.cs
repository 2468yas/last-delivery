using System.Collections.Generic;
using UnityEngine;

// A slow bolt of static fired by a Static Wisp. Flies in a straight line; if it reaches
// her it jolts the pizza stack. The player's bell destroys any bolt inside its ring.
public class StaticBolt : MonoBehaviour
{
    public static readonly List<StaticBolt> All = new List<StaticBolt>();

    const float Lifetime = 3.5f;
    const float HitRadius = 0.6f;

    Vector2 velocity;
    float swayDamage;
    bool thief;           // final demo: fired by a memory ghost on Friday's bridge
    float age;
    SpriteRenderer sr;

    public static void Spawn(Vector2 from, Vector2 target, float speed, float swayDamage, bool thief = false)
    {
        StaticBolt bolt = new GameObject("Static Bolt").AddComponent<StaticBolt>();
        bolt.transform.position = from;
        Vector2 dir = (target - from).normalized;
        if (dir == Vector2.zero) dir = Vector2.right;
        bolt.velocity = dir * speed;
        bolt.swayDamage = swayDamage;
        bolt.thief = thief;
        bolt.sr = bolt.gameObject.AddComponent<SpriteRenderer>();
        bolt.sr.sprite = EnemyArt.Get("static_bolt", new Color(0.6f, 1f, 1f), 8, 8);
        bolt.sr.sortingOrder = 7;
    }

    void OnEnable() { All.Add(this); }
    void OnDisable() { All.Remove(this); }

    void Update()
    {
        PlayerMovement p = PlayerMovement.Instance;
        if (p == null || !p.enabled) return;   // frozen while reading notes

        age += Time.deltaTime;
        transform.position += (Vector3)(velocity * Time.deltaTime);
        transform.Rotate(0f, 0f, 720f * Time.deltaTime);
        sr.color = new Color(1f, 1f, 1f, 0.6f + 0.4f * Mathf.PingPong(Time.time * 10f, 1f));

        // aimed at the stack, so measure from a point a little above her feet
        Vector2 stackPoint = p.FeetPosition + new Vector2(0f, 0.6f);
        if (Vector2.Distance(transform.position, stackPoint) < HitRadius)
        {
            if (thief && MemoryFight.Active)
            {
                MemoryFight.Steal(transform.position);
                Destroy(gameObject);
                return;
            }
            StackBalance stack = p.GetComponent<StackBalance>();
            if (stack != null && PizzaStack.HasPizza && !PizzaStack.Crushed)
                stack.Push(Mathf.Sign(velocity.x == 0f ? 1f : velocity.x) * swayDamage);
            p.RumbleFor(0.3f, 0.8f, 0.15f);
            FloatingText.Spawn("zap!", stackPoint + new Vector2(0f, 1.6f), new Color(0.6f, 1f, 1f));
            AudioManager.Play("wobble", 0.6f);
            Destroy(gameObject);
            return;
        }

        if (age > Lifetime) Destroy(gameObject);
    }

    // called by the bell
    public void Pop()
    {
        FloatingText.Spawn("pop", transform.position, new Color(0.8f, 1f, 1f));
        Destroy(gameObject);
    }
}
