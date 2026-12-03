namespace TableTopSheets.Engine.Tests.Campaigns;

/// <summary>
///   Clock the tests can move forward (invite expiry)
/// </summary>
public sealed class TestTime: TimeProvider
{
  private DateTimeOffset _now = new(2026, 12, 1, 12, 0, 0, TimeSpan.Zero);

  public override DateTimeOffset GetUtcNow() => this._now;

  public void Advance(TimeSpan span) => this._now += span;
}
