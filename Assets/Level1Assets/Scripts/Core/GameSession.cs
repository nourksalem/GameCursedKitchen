// Lab 7 carry-over: static fields survive SceneManager.LoadScene, so the pantry scene knows Mina has the Moonberry.
public static class GameSession
{
    public const int totalIngredients = 5;

    public static bool hasMoonberry = false;
    public static int ingredientsCollected = 0;
    public static bool skipIntroOnce = false; //set by Restart so the opening plays only on a fresh start

    public static void ResetLevelOne()
    {
        hasMoonberry = false;
        ingredientsCollected = 0;
    }

    public static void CollectMoonberry()
    {
        if (hasMoonberry) return;
        hasMoonberry = true;
        ingredientsCollected++;
    }
}
