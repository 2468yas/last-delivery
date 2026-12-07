using UnityEngine;

// Trees, lampposts and props in the town: drawn in front of the player when she's behind them
// (further up the screen), and behind her when she's in front. Player sprites sit at order 5.
[RequireComponent(typeof(SpriteRenderer))]
public class YSort : MonoBehaviour
{
    public int behindOrder = 4;
    public int frontOrder = 6;

    SpriteRenderer sr;
    float baseY;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        baseY = sr.bounds.min.y;
    }

    void LateUpdate()
    {
        PlayerMovement p = PlayerMovement.Instance;
        if (p == null) return;
        // only bother when she's close
        Vector2 feet = p.FeetPosition;
        if (Mathf.Abs(feet.x - transform.position.x) > 4f || Mathf.Abs(feet.y - baseY) > 4f) return;
        sr.sortingOrder = baseY < feet.y ? frontOrder : behindOrder;
    }
}
