using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;

public class MobileDashButtonTests
{
    [Test]
    public void ConsumePress_NoPress_ReturnsFalse()
    {
        GameObject buttonObject = new GameObject("TestDashButton");
        MobileDashButton button =
            buttonObject.AddComponent<MobileDashButton>();

        Assert.IsFalse(button.ConsumePress());

        Object.DestroyImmediate(buttonObject);
    }

    [Test]
    public void PointerDown_RegistersDashPress()
    {
        GameObject buttonObject = new GameObject("TestDashButton");
        MobileDashButton button =
            buttonObject.AddComponent<MobileDashButton>();

        PointerEventData eventData =
            new PointerEventData(null);

        button.OnPointerDown(eventData);

        Assert.IsTrue(button.ConsumePress());

        Object.DestroyImmediate(buttonObject);
    }

    [Test]
    public void ConsumePress_OnlyRegistersOnce()
    {
        GameObject buttonObject = new GameObject("TestDashButton");
        MobileDashButton button =
            buttonObject.AddComponent<MobileDashButton>();

        PointerEventData eventData =
            new PointerEventData(null);

        button.OnPointerDown(eventData);

        Assert.IsTrue(button.ConsumePress());
        Assert.IsFalse(button.ConsumePress());

        Object.DestroyImmediate(buttonObject);
    }
}