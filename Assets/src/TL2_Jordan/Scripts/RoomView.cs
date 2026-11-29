using UnityEngine;

public class RoomView : MonoBehaviour
{
    [SerializeField] private RoomType roomType;
    private Room logicalRoom;
    public bool IsCombatLocked { get; private set; }

    public void ConfigureFootprint(Room room, Vector2 cellSize)
    {
        if (room.GridSize == Vector2Int.one)
            return;
        float halfWidth = cellSize.x * room.GridSize.x * 0.5f;
        float halfHeight = cellSize.y * room.GridSize.y * 0.5f;
        // Resize the floor and perimeter separately so doorway widths stay unchanged.
        Transform floor = transform.Find("Floor");
        if (floor != null)
            floor.localScale = new Vector3(halfWidth * 2f - 0.75f, halfHeight * 2f - 0.875f, 1f);
        Transform decorations = transform.Find("BossDecorations");
        if (decorations != null)
            decorations.localScale = new Vector3(room.GridSize.x, room.GridSize.y, 1f);
        foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
        {
            bool horizontal = direction == Direction.North || direction == Direction.South;
            Vector2Int doorCell = room.GetDoorwayCell(direction) - room.GetPosition();
            float offset = horizontal
                ? (doorCell.x - (room.GridSize.x - 1) * 0.5f) * cellSize.x
                : (doorCell.y - (room.GridSize.y - 1) * 0.5f) * cellSize.y;
            if (!room.HasNeighbor(direction)) offset = 0f;
            float halfSpan = horizontal ? halfWidth : halfHeight;
            float edge = horizontal ? halfHeight - 0.25f : halfWidth - 0.25f;
            if (direction == Direction.South || direction == Direction.West) edge = -edge;
            float gap = horizontal ? 4f : 2f;
            SetWallGeometry(direction + "DoorBlocker", horizontal, offset, edge, gap);
            string first = horizontal ? direction + "WallLeft" : direction + "WallBottom";
            if (direction == Direction.East) first = "EastWallBotoom"; // Existing prefab spelling.
            string second = horizontal ? direction + "WallRight" : direction + "WallTop";
            float leftEnd = offset - gap * 0.5f;
            float rightStart = offset + gap * 0.5f;
            SetWallGeometry(first, horizontal, (-halfSpan + leftEnd) * 0.5f, edge, halfSpan + leftEnd);
            SetWallGeometry(second, horizontal, (halfSpan + rightStart) * 0.5f, edge, halfSpan - rightStart);
        }
    }

    private void SetWallGeometry(string wallName, bool horizontal, float along, float edge, float length)
    {
        Transform wall = transform.Find(wallName);
        if (wall == null) return;
        wall.localPosition = horizontal ? new Vector3(along, edge, 0f) : new Vector3(edge, along, 0f);
        wall.localScale = horizontal ? new Vector3(length, 0.5f, 1f) : new Vector3(0.5f, length, 1f);
    }

    public void KeepPlayerInside(Transform player)
    {
        if (!IsCombatLocked || player == null)
            return;
        // Walking and dashing change the Transform directly. Clamp after movement
        // as well as enabling colliders, so a large step cannot skip the barrier.
        Bounds footprint = new Bounds(player.position, Vector3.one * 0.5f);
        foreach (Collider2D collider in player.GetComponentsInChildren<Collider2D>())
            if (collider.enabled && !collider.isTrigger)
                footprint.Encapsulate(collider.bounds);
        BoxCollider2D north = transform.Find("NorthDoorBlocker")?.GetComponent<BoxCollider2D>();
        BoxCollider2D south = transform.Find("SouthDoorBlocker")?.GetComponent<BoxCollider2D>();
        BoxCollider2D east = transform.Find("EastDoorBlocker")?.GetComponent<BoxCollider2D>();
        BoxCollider2D west = transform.Find("WestDoorBlocker")?.GetComponent<BoxCollider2D>();
        if (north == null || south == null || east == null || west == null)
            return;
        Vector3 position = player.position;
        Vector3 minOffset = footprint.min - position;
        Vector3 maxOffset = footprint.max - position;
        position.x = Mathf.Clamp(position.x, west.bounds.max.x + 0.1f - minOffset.x,
            east.bounds.min.x - 0.1f - maxOffset.x);
        position.y = Mathf.Clamp(position.y, south.bounds.max.y + 0.1f - minOffset.y,
            north.bounds.min.y - 0.1f - maxOffset.y);
        player.position = position;
    }

    public void SetCombatLocked(bool locked)
    {
        IsCombatLocked = locked;
        if (logicalRoom != null)
            RefreshDoorways();
    }

    // Do not close a doorway until the player's whole footprint has passed it.
    public bool CanCloseDoorsAround(Transform player)
    {
        if (player == null || logicalRoom == null)
            return false;
        Bounds footprint = new Bounds(player.position, Vector3.one * 0.5f);
        foreach (Collider2D collider in player.GetComponentsInChildren<Collider2D>())
            if (collider.enabled && !collider.isTrigger)
                footprint.Encapsulate(collider.bounds);

        foreach (Direction direction in System.Enum.GetValues(typeof(Direction)))
        {
            Transform door = transform.Find(direction + "DoorBlocker");
            BoxCollider2D box = door != null ? door.GetComponent<BoxCollider2D>() : null;
            if (box == null)
                return false;
            Vector3 center = door.TransformPoint(box.offset);
            Vector3 size = door.TransformVector(box.size);
            float halfX = Mathf.Abs(size.x) * 0.5f;
            float halfY = Mathf.Abs(size.y) * 0.5f;
            const float clearance = 0.1f;
            if (direction == Direction.North && footprint.max.y >= center.y - halfY - clearance ||
                direction == Direction.South && footprint.min.y <= center.y + halfY + clearance ||
                direction == Direction.East && footprint.max.x >= center.x - halfX - clearance ||
                direction == Direction.West && footprint.min.x <= center.x + halfX + clearance)
                return false;
        }
        return true;
    }

    public RoomType GetRoomType()
    {
        return roomType;
    }

    public void ApplyLayout(Room room)
    {
        if (room == null || room.FloorMarkers.Count == 0)
            return;

        // Reuse the base room's square wall sprite for small, nonblocking floor lights.
        Transform wall = transform.Find("NorthDoorBlocker");
        SpriteRenderer template = wall != null ? wall.GetComponent<SpriteRenderer>() : null;
        if (template == null || template.sprite == null)
            return;

        var markers = new GameObject("LayoutGuideLights");
        markers.transform.SetParent(transform, false);
        foreach (Vector2 position in room.FloorMarkers)
        {
            var marker = new GameObject("GuideLight");
            marker.transform.SetParent(markers.transform, false);
            marker.transform.localPosition = position;
            marker.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
            var renderer = marker.AddComponent<SpriteRenderer>();
            renderer.sprite = template.sprite;
            renderer.sortingLayerID = template.sortingLayerID;
            renderer.sortingOrder = 4;
            renderer.color = room is BossRoom
                ? new Color(1f, 0.2f, 0.25f) : new Color(0.2f, 0.9f, 1f);
        }
        if (room is CorridorRoom corridor && corridor.BossEntranceDirection.HasValue)
            AddBossApproachWarnings(corridor.BossEntranceDirection.Value, template, markers.transform);
    }

    private void AddBossApproachWarnings(Direction direction, SpriteRenderer template, Transform lights)
    {
        Vector2 forward = direction == Direction.North ? Vector2.up :
            direction == Direction.South ? Vector2.down :
            direction == Direction.East ? Vector2.right : Vector2.left;
        Vector2 across = new Vector2(-forward.y, forward.x);
        Color red = new Color(1f, 0.12f, 0.08f);
        // The red branch identifies the boss exit; other exits retain their cyan guides.
        foreach (Transform light in lights)
            if (Vector2.Dot(light.localPosition, forward) > 0f)
                light.GetComponent<SpriteRenderer>().color = red;
        Transform decorations = transform.Find("CorridorDecorations");
        if (decorations != null)
            foreach (SpriteRenderer renderer in decorations.GetComponentsInChildren<SpriteRenderer>())
                if (renderer.name.Contains("NavigationLight")) renderer.color = red;

        var warnings = new GameObject("BossApproachWarnings");
        warnings.transform.SetParent(transform, false);
        bool vertical = forward.x == 0f;
        float angle = Mathf.Atan2(forward.y, forward.x) * Mathf.Rad2Deg;
        // Paired bars form chevrons pointing toward the actual randomized entrance.
        for (int i = 0; i < 3; i++)
        {
            float distance = (vertical ? 1.5f : 2.5f) * (i + 1);
            for (int side = -1; side <= 1; side += 2)
                AddWarningSprite("BossDirectionChevron", warnings.transform, template,
                    forward * (distance - 0.25f) + across * (side * 0.25f),
                    new Vector2(0.7f, 0.12f), angle - side * 45f, red);
        }
        // Alternating amber/dark stripes sit just inside the boss doorway.
        for (int i = 0; i < 8; i++)
        {
            float width = vertical ? 3.6f : 1.6f;
            Vector2 position = forward * (vertical ? 5f : 9f) + across * ((i - 3.5f) * width / 8f);
            AddWarningSprite("BossDoorHazardStripe", warnings.transform, template, position,
                new Vector2(width / 8f, 0.28f), angle + 90f,
                i % 2 == 0 ? new Color(1f, 0.65f, 0.08f) : new Color(0.12f, 0.06f, 0.04f));
        }
    }

    private static void AddWarningSprite(string name, Transform parent, SpriteRenderer template,
        Vector2 position, Vector2 size, float angle, Color color)
    {
        var marker = new GameObject(name);
        marker.transform.SetParent(parent, false);
        marker.transform.localPosition = position;
        marker.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        marker.transform.localScale = new Vector3(size.x, size.y, 1f);
        var renderer = marker.AddComponent<SpriteRenderer>();
        renderer.sprite = template.sprite;
        renderer.sortingLayerID = template.sortingLayerID;
        renderer.sortingOrder = 4;
        renderer.color = color;
    }

    public void ConfigureDoorways(Room room)
    {
        if (room == null)
            return;

        logicalRoom = room;
        RefreshDoorways();
    }

    private void RefreshDoorways()
    {
        Room room = logicalRoom;
        // These wall pieces are inherited from BaseRoom by every room variant.
        SetDoorwayBlocked("NorthDoorBlocker", IsCombatLocked || !room.HasNeighbor(Direction.North));
        SetDoorwayBlocked("SouthDoorBlocker", IsCombatLocked || !room.HasNeighbor(Direction.South));
        SetDoorwayBlocked("EastDoorBlocker", IsCombatLocked || !room.HasNeighbor(Direction.East));
        SetDoorwayBlocked("WestDoorBlocker", IsCombatLocked || !room.HasNeighbor(Direction.West));
    }

    private void SetDoorwayBlocked(string blockerName, bool blocked)
    {
        Transform blocker = transform.Find(blockerName);
        if (blocker == null)
        {
            Debug.LogWarning("Missing doorway wall: " + blockerName, this);
            return;
        }

        // This toggles both the visible wall and its collider together.
        blocker.gameObject.SetActive(blocked);
    }
}
