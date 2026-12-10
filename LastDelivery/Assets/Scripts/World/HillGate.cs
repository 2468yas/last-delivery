using UnityEngine;

// Final demo: on some nights a Doorkeeper guards the bottom of Bell Hill instead of June's door.
// A barrier blocks Hill Rd where the switchbacks start; it opens when the Doorkeeper is beaten.
// Because it's at the start of the hard route (and she walks past it all night), the player can
// plan: fight it now, do the downtown orders first, or take the late tip on June's pizza.
// ShiftManager creates it on nights with StoryData hillGuard = true when June has an order.
public class HillGate : MonoBehaviour
{
    public const string GuardKey = "bell_hill";            // Doorkeeper.Guard / IsGuarding key
    public const string HouseOnTheHill = "june_14_elm";

    static readonly Vector2 BarrierPos = new Vector2(-14f, 12.8f);   // Hill Rd, just below the first switchback
    static readonly Vector2 KeeperPos = new Vector2(-14f, 11.4f);

    public static HillGate Instance { get; private set; }
    public static bool Closed => Instance != null && Instance.closed;

    // Friday's last order: the same kind of guard at the west end of Mill Bridge
    public const string BridgeKey = "mill_bridge";
    static readonly Vector2 BridgeBarrierPos = new Vector2(44.05f, 8f);   // where the CLOSED gate stood all week
    static readonly Vector2 BridgeKeeperPos = new Vector2(41.6f, 8f);
    public static HillGate Bridge { get; private set; }
    public static bool BridgeClosed => Bridge != null && Bridge.closed;

    bool closed = true;
    GameObject barrier;
    string key, openText;

    public static HillGate Create(EnemySpawner spawner)
    {
        HillGate gate = Build("Bell Hill Gate", GuardKey, BarrierPos, 90f, new Vector3(1f, 1.3f, 1f), new Vector2(0.8f, 4.2f), "The way up Bell Hill is open");
        Instance = gate;
        spawner.SpawnHillKeeper(KeeperPos);
        return gate;
    }

    public static HillGate CreateBridge(EnemySpawner spawner)
    {
        HillGate gate = Build("Mill Bridge Guard", BridgeKey, BridgeBarrierPos, 0f, Vector3.one, new Vector2(1.2f, 4.6f), "The way onto Mill Bridge is open");
        Bridge = gate;
        spawner.SpawnHillKeeper(BridgeKeeperPos, BridgeKey);
        return gate;
    }

    static HillGate Build(string name, string key, Vector2 pos, float rotation, Vector3 scale, Vector2 collider, string openText)
    {
        HillGate gate = new GameObject(name).AddComponent<HillGate>();
        gate.key = key;
        gate.openText = openText;
        gate.barrier = new GameObject("Barrier");
        gate.barrier.transform.SetParent(gate.transform, false);
        gate.barrier.transform.position = pos;
        gate.barrier.transform.rotation = Quaternion.Euler(0f, 0f, rotation);   // the bridge gate art (turned across Hill Rd for the hill)
        gate.barrier.transform.localScale = scale;
        SpriteRenderer sr = gate.barrier.AddComponent<SpriteRenderer>();
        sr.sprite = Resources.Load<Sprite>("Art/Town/gate");
        sr.sortingOrder = 3;
        BoxCollider2D box = gate.barrier.AddComponent<BoxCollider2D>();
        box.size = collider;                                                     // spans the road and sidewalks
        return gate;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (Bridge == this) Bridge = null;
    }

    void Update()
    {
        if (!closed || Doorkeeper.IsGuarding(key)) return;
        closed = false;
        barrier.SetActive(false);
        AudioManager.Play("door_open");
        Toast.Show(openText);
    }
}
