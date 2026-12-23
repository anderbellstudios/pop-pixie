#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.SceneManagement;

public class MainMenuTest : ABaseTest {
  private IEnumerator Setup() {
    yield return CommonSetup();
  }

  [UnityTest, Retry(3)]
  public IEnumerator PercyScreenshot() {
    yield return Setup();

    LevelCompletionData.CompleteLevel(1);
    GameData.Save();

    SceneManager.LoadScene("Main Menu");
    yield return new WaitForSeconds(0.5f);

    yield return TakePercyScreenshot("MainMenu");

    yield return ClickByText("New game");
    yield return TakePercyScreenshot("MainMenu.Confirm");
  }

  [UnityTest, Retry(3)]
  public IEnumerator StartsNewGameFirstTime() {
    yield return Setup();
    SceneManager.LoadScene("Main Menu");
    yield return new WaitForSeconds(0.5f);
    yield return ClickByText("New game");
    yield return AwaitSceneChange("Intro Cutscene");
  }

  [UnityTest, Retry(3)]
  public IEnumerator ContinuesGame() {
    yield return Setup();

    LevelCompletionData.CompleteLevel(1);
    GameData.Save();
    GameData.Reset();
    Assert.AreEqual(LevelCompletionData.LevelCompleted, 0);

    SceneManager.LoadScene("Main Menu");
    yield return new WaitForSeconds(0.5f);

    yield return ClickByText("Continue");
    yield return AwaitSceneChange("Elevator");
    Assert.AreEqual(LevelCompletionData.LevelCompleted, 1);
  }

  [UnityTest, Retry(3)]
  public IEnumerator StartsNewGameSecondTime() {
    yield return Setup();

    LevelCompletionData.CompleteLevel(1);
    GameData.Save();

    SceneManager.LoadScene("Main Menu");
    yield return new WaitForSeconds(0.5f);

    yield return ClickByText("New game");
    yield return ClickByText("Cancel");
    yield return ClickByText("New game");
    yield return ClickByText("Reset progress");
    yield return AwaitSceneChange("Intro Cutscene");

    Assert.AreEqual(LevelCompletionData.LevelCompleted, 0);
  }
}
#endif
