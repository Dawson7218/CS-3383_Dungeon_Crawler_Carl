#if UNITY_EDITOR
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.TestTools;

public class RunGameStateIntegrationTests
{
    private GameObject root;
    private GameObject temporaryIntegration;
    private MetaRunIntegration integration;
    private GameState previousState;
    private GameState sharedState;
    private GameStateManager manager;
    private GameSceneController controller;

    [SetUp]
    public void SetUp()
    {
        integration = MetaRunIntegration.Instance;
        if (integration == null)
        {
            temporaryIntegration = new GameObject("TestRuntimeIntegration");
            integration = temporaryIntegration.AddComponent<MetaRunIntegration>();
            integration.enabled = false;
        }
        previousState = integration.gameState;
        integration.gameState = null;
        root = new GameObject("TestRunStateConnection");
        sharedState = ScriptableObject.CreateInstance<GameState>();
        manager = root.AddComponent<GameStateManager>();
        manager.enabled = false;
        manager.gameState = sharedState;
        controller = root.AddComponent<GameSceneController>();
        controller.enabled = false;
    }

    [TearDown]
    public void TearDown()
    {
        integration.gameState = previousState;
        Object.DestroyImmediate(root);
        Object.DestroyImmediate(sharedState);
        if (temporaryIntegration != null) Object.DestroyImmediate(temporaryIntegration);
    }

    private void Connect()
    {
        typeof(GameSceneController).GetMethod("ConfigureRunGameState", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(controller, null);
    }

    [Test]
    public void RuntimeIntegrationReceivesTheManagersSharedStateAndBossDefeatSetsWinFlag()
    {
        Connect();
        Assert.That(integration.gameState, Is.SameAs(manager.gameState));
        Assert.That(sharedState.hasWon, Is.False);
        LogAssert.Expect(LogType.Error, "Boss dead"); // Existing teammate diagnostic.
        typeof(MetaRunIntegration).GetMethod("BossDefeated", BindingFlags.Instance | BindingFlags.NonPublic)
            .Invoke(integration, null);
        Assert.That(manager.gameState.hasWon, Is.True);
    }

    [Test]
    public void MissingManagerStateDoesNotReplaceAnExistingIntegrationState()
    {
        integration.gameState = sharedState;
        manager.gameState = null;
        Connect();
        Assert.That(integration.gameState, Is.SameAs(sharedState));
    }

    [Test]
    public void WinSceneIsEnabledInTheBuildSceneList()
    {
        Assert.That(EditorBuildSettings.scenes.Any(scene => scene.enabled &&
            scene.path == "Assets/src/TL1_Dawson/Scenes/WinScene.unity"), Is.True);
    }
}
#endif
