using SignalLost.SaveLoad;
using UnityEditor;

namespace SignalLost.EditorTools
{
    /// <summary>
    /// Signal Lost &gt; Debug &gt; Save Load Self-Test (12-07): enters Play mode and runs <see cref="SaveSelfTest"/>, which
    /// saves and loads at every quest on every island and checks the game comes back the same. It takes a while (the
    /// developer menu plays each quest through); the report goes to the Console and to save-selftest.txt in the game's
    /// data folder. Your own save slots and camp save are put back afterwards.
    /// </summary>
    public static class SaveSelfTestMenu
    {
        private const string Pending = "SignalLost.SaveSelfTest.Island"; // SaveSelfTest.PendingKey

        [MenuItem("Signal Lost/Debug/Save Load Self-Test (whole game)")]
        private static void RunAll() => Start(-1);

        [MenuItem("Signal Lost/Debug/Save Load Self-Test (this island)")]
        private static void RunOne()
        {
            int island = SignalLost.Progression.StageSkip.IndexOfScene(UnityEditor.SceneManagement.EditorSceneManager.GetActiveScene().name);
            Start(island < 0 ? 0 : island);
        }

        private static void Start(int island)
        {
            if (EditorApplication.isPlaying)
            {
                SaveSelfTest.Begin(island);
                return;
            }
            SessionState.SetInt(Pending, island + 1);
            EditorApplication.isPlaying = true;
        }
    }
}
