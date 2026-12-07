using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class KitchenSceneHandoff : MonoBehaviour
{
    public Transform traveler;
    public string destination;
    public string prompt;
    public bool requiresBasil;
    public bool arrival;
    public bool showMealArrival;

    public static int CarriedHealth { get; private set; } = -1;
    private float curtain;
    private bool loading;
    private GUIStyle style;

    private bool AtDoor => traveler && (traveler.position - transform.position).sqrMagnitude < 8;

    private void Start()
    {
        curtain = arrival ? 1 : 0;
    }

    private void Update()
    {
        if (loading) return;
        curtain = Mathf.MoveTowards(curtain, 0, Time.unscaledDeltaTime * 1.8f);
        if (!requiresBasil || !AtDoor || !Input.GetKeyDown(KeyCode.E) || !Inventory.ingredients[2]) return;
        PlayerStats stats = traveler.GetComponent<PlayerStats>();
        CarriedHealth = stats ? stats.health : -1;
        Depart();
    }

    public static int ConsumeArrivalHealth()
    {
        int health = CarriedHealth;
        CarriedHealth = -1;
        return health;
    }

    public void Depart()
    {
        if (!loading && Application.CanStreamedLevelBeLoaded(destination))
            StartCoroutine(FadeAndLoad());
    }

    private IEnumerator FadeAndLoad()
    {
        loading = true;
        while (curtain < 1)
        {
            curtain = Mathf.MoveTowards(curtain, 1, Time.unscaledDeltaTime * 2.25f);
            yield return null;
        }
        if (arrival && MagicalKitchen.HasHearthEggs)
            SceneManager.sceneLoaded += ShowMealArrival;
        yield return SceneManager.LoadSceneAsync(destination);
    }

    private static void ShowMealArrival(Scene scene, LoadSceneMode mode)
    {
        SceneManager.sceneLoaded -= ShowMealArrival;
        var message = new GameObject("Hearth Eggs arrival").AddComponent<KitchenSceneHandoff>();
        message.arrival = true;
        message.showMealArrival = true;
    }

    private void OnGUI()
    {
        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = Mathf.Clamp(Screen.height / 31, 14, 26), wordWrap = true };
            style.normal.textColor = new Color(1, .89f, .68f);
        }

        string label = requiresBasil && AtDoor
            ? Inventory.ingredients[2] ? "E  Enter the Magical Kitchen" : "The enchanted basil opens the kitchen passage."
            : showMealArrival
                ? MagicalKitchen.HasHearthEggs ? "The Creature's Hideout  •  Mina carries the Hearth Eggs" : "The Creature's Hideout"
                : prompt;
        if (!string.IsNullOrEmpty(label))
        {
            Rect box = new Rect(Screen.width * .22f, Screen.height * .85f, Screen.width * .56f, Screen.height * .085f);
            Tint(box, new Color(.035f, .06f, .09f, .89f));
            GUI.Label(box, label, style);
        }
        if (curtain > 0)
        {
            int priorDepth = GUI.depth;
            GUI.depth = -100;
            Tint(new Rect(0, 0, Screen.width, Screen.height), new Color(.01f, .016f, .025f, curtain));
            GUI.depth = priorDepth;
        }
    }

    private static void Tint(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }
}
