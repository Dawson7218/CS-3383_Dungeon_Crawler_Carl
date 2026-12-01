using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

public class VirtualJoystickTests
{
    private GameObject joystickObject;
    private VirtualJoystick joystick;
    private RectTransform background;

    [SetUp]
    public void Setup()
    {
        joystickObject = new GameObject(
            "TestJoystick",
            typeof(RectTransform)
        );

        background =
            joystickObject.GetComponent<RectTransform>();

        background.sizeDelta = new Vector2(200f, 200f);

        joystick =
            joystickObject.AddComponent<VirtualJoystick>();
    }

    [TearDown]
    public void Cleanup()
    {
        Object.DestroyImmediate(joystickObject);
    }

    [Test]
    public void InitialDirection_IsZero()
    {
        Assert.AreEqual(Vector2.zero, joystick.Direction);
    }

    [Test]
    public void PointerDown_UpdatesJoystickDirection()
    {
        joystick.SendMessage("Start");

        PointerEventData eventData =
            new PointerEventData(null);

        eventData.pointerId = 1;
        eventData.position = new Vector2(150f, 100f);

        joystick.OnPointerDown(eventData);

        Assert.Greater(joystick.Direction.x, 0f);
    }

    [Test]
    public void PointerUp_ResetsJoystickDirection()
    {
        joystick.SendMessage("Start");

        PointerEventData eventData =
            new PointerEventData(null);

        eventData.pointerId = 1;
        eventData.position = new Vector2(150f, 100f);

        joystick.OnPointerDown(eventData);
        joystick.OnPointerUp(eventData);

        Assert.AreEqual(Vector2.zero, joystick.Direction);
    }
}
