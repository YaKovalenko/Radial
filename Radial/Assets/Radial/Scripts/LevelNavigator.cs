using UnityEngine.SceneManagement;

namespace Radial
{
    /// <summary>Moves to the next level by reloading the gameplay scene; the new scene graph builds the selected level.</summary>
    public class LevelNavigator
    {
        readonly LevelProgress _progress;

        public LevelNavigator(LevelProgress progress) => _progress = progress;

        public void GoToNextLevel()
        {
            _progress.SelectNext();
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
