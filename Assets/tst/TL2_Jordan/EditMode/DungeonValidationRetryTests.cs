using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

public class RetryTestDungeonGenerator : DungeonGenerator
{
    public int CandidatesBuilt;
    public bool AlwaysReject;

    protected override List<Room> CreateCandidate(System.Random random, int count)
    {
        List<Room> candidate = base.CreateCandidate(random, count);
        CandidatesBuilt++;
        if (AlwaysReject || CandidatesBuilt == 1)
            candidate.RemoveAt(candidate.Count - 1);
        return candidate;
    }
}

public class DungeonValidationRetryTests
{
    private GameObject root;
    private RetryTestDungeonGenerator generator;

    [SetUp]
    public void SetUp()
    {
        root = new GameObject("DungeonValidationRetryTests");
        generator = root.AddComponent<RetryTestDungeonGenerator>();
    }

    [TearDown]
    public void TearDown() => Object.DestroyImmediate(root);

    private static string Signature(IEnumerable<Room> rooms)
    {
        return string.Join("|", rooms.Select(room => room.GetPosition() + ":" + room.getRoomType() + ":" +
            string.Join(",", Enum.GetValues(typeof(Direction)).Cast<Direction>()
                .Select(direction => room.GetNeighbor(direction)?.GetPosition().ToString() ?? "null"))));
    }

    [Test]
    public void InvalidCandidateIsRetriedWithoutPublishingAndRetryIsDeterministic()
    {
        int generated = 0, changed = 0;
        generator.OnRoomGenerated += room => generated++;
        generator.OnRoomChanged += room => changed++;
        LogAssert.Expect(LogType.Warning, new Regex("Rejected dungeon candidate.*attempt 1"));
        generator.GenerateRun(12345, 20);
        Assert.That(generator.LastGenerationAttempts, Is.EqualTo(2));
        Assert.That(generated, Is.EqualTo(20));
        Assert.That(changed, Is.EqualTo(1));
        Assert.That(RoomMapValidator.TryValidate(generator.GetAllRooms(), 20, out _), Is.True);
        string first = Signature(generator.GetAllRooms());
        generator.CandidatesBuilt = 0;
        LogAssert.Expect(LogType.Warning, new Regex("Rejected dungeon candidate.*attempt 1"));
        generator.GenerateRun(12345, 20);
        Assert.That(Signature(generator.GetAllRooms()), Is.EqualTo(first));
    }

    [Test]
    public void RepeatedInvalidCandidatesStopWithoutPublishingAMap()
    {
        generator.AlwaysReject = true;
        int events = 0;
        generator.OnRoomGenerated += room => events++;
        generator.OnRoomChanged += room => events++;
        for (int i = 0; i < 8; i++)
            LogAssert.Expect(LogType.Warning, new Regex("Rejected dungeon candidate"));
        Assert.Throws<InvalidOperationException>(() => generator.GenerateRun(12345, 20));
        Assert.That(generator.LastGenerationAttempts, Is.EqualTo(8));
        Assert.That(generator.GetAllRooms(), Is.Empty);
        Assert.That(generator.GetCurrentRoom(), Is.Null);
        Assert.That(events, Is.Zero);
    }
}
