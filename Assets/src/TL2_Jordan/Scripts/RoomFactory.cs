using UnityEngine;

public class RoomFactory
{
    // Factory method: clients request a type without constructing room subclasses.
    public virtual Room CreateRoom(RoomType type)
    {
        Room room;
        switch (type)
        {
            case RoomType.CombatRoom: room = new CombatRoom(); break;
            case RoomType.TreasureRoom: room = new TreasureRoom(); break;
            case RoomType.CorridorRoom: room = new CorridorRoom(); break;
            case RoomType.BossRoom: room = new BossRoom(); break;
            default:
                Debug.LogError("RoomFactory cannot create unknown room type: " + type);
                return null;
        }
        room.SetRoomType(type);
        return room;
    }
}
