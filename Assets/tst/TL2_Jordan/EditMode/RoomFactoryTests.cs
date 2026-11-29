using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

public class RoomFactoryTests
{
    [Test]
    public void FactoryCreatesFourHundredCorrectTypedIndependentRooms()
    {
        var factory = new RoomFactory();
        var created = new System.Collections.Generic.HashSet<Room>();
        foreach (RoomType type in new[] { RoomType.CombatRoom, RoomType.TreasureRoom, RoomType.CorridorRoom, RoomType.BossRoom })
        for (int i = 0; i < 100; i++)
        {
            Room room = factory.CreateRoom(type);
            Assert.That(room.getRoomType(), Is.EqualTo(type));
            Assert.That(created.Add(room), Is.True);
            switch (type)
            {
                case RoomType.CombatRoom: Assert.That(room, Is.TypeOf<CombatRoom>()); break;
                case RoomType.TreasureRoom: Assert.That(room, Is.TypeOf<TreasureRoom>()); break;
                case RoomType.CorridorRoom: Assert.That(room, Is.TypeOf<CorridorRoom>()); break;
                case RoomType.BossRoom: Assert.That(room, Is.TypeOf<BossRoom>()); break;
            }
        }
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(999)]
    public void UnsupportedTypesAreLoggedAndRejected(int value)
    {
        RoomType type = (RoomType)value;
        LogAssert.Expect(LogType.Error, "RoomFactory cannot create unknown room type: " + type);
        Assert.That(new RoomFactory().CreateRoom(type), Is.Null);
    }
}
