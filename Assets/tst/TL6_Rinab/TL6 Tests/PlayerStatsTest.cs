using NUnit.Framework;

public class PlayerStatsTests
{
    [Test]
    public void InitializeStats_DefaultValues()
    {
        PlayerStats stats = new PlayerStats();

        Assert.AreEqual(100, stats.maxHP);
        Assert.AreEqual(100, stats.currentHP);
        Assert.AreEqual(5f, stats.moveSpeed);
        Assert.AreEqual(10, stats.attackPower);
    }

    [Test]
    public void TakeDamage_ReducesHealth()
    {
        PlayerStats stats = new PlayerStats();

        stats.TakeDamage(30);

        Assert.AreEqual(70, stats.currentHP);
    }

    [Test]
    public void TakeDamage_AppliesDefense()
    {
        PlayerStats stats = new PlayerStats(
            defense: 5
        );

        stats.TakeDamage(20);

        Assert.AreEqual(85, stats.currentHP);
    }

    [Test]
    public void TakeDamage_MinimumDamageIsOne()
    {
        PlayerStats stats = new PlayerStats(
            defense: 20
        );

        stats.TakeDamage(10);

        Assert.AreEqual(99, stats.currentHP);
    }

    [Test]
    public void Heal_IncreasesHealth()
    {
        PlayerStats stats = new PlayerStats();

        stats.TakeDamage(40);
        stats.Heal(20);

        Assert.AreEqual(80, stats.currentHP);
    }

    [Test]
    public void Heal_DoesNotExceedMaximumHealth()
    {
        PlayerStats stats = new PlayerStats();

        stats.Heal(50);

        Assert.AreEqual(100, stats.currentHP);
    }

    [Test]
    public void IsDead_ReturnsTrueWhenHealthReachesZero()
    {
        PlayerStats stats = new PlayerStats();

        stats.TakeDamage(100);

        Assert.IsTrue(stats.IsDead());
    }

    [Test]
    public void ModifyMoveSpeed_ChangesMovementSpeed()
    {
        PlayerStats stats = new PlayerStats();

        stats.ModifyMoveSpeed(2f);

        Assert.AreEqual(7f, stats.moveSpeed);
    }

    [Test]
    public void ModifyAttackPower_ChangesAttackPower()
    {
        PlayerStats stats = new PlayerStats();

        stats.ModifyAttackPower(5);

        Assert.AreEqual(15, stats.attackPower);
    }
}
