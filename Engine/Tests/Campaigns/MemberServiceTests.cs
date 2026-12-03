using Microsoft.EntityFrameworkCore;
using TableTopSheets.Common.Enum.Campaign;
using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Tests.Campaigns;

public class MemberServiceTests
{
  #region Listing

  [Fact]
  public async Task ListHasTheDmFirstThenEachPlayerWithTheirCharacters()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    Guid thorin = await world.AddCharacterAsync(CampaignWorld.AliceId, "Thorin");
    Guid second = await world.AddCharacterAsync(CampaignWorld.AliceId, "Balin");
    Guid dmCharacter = await world.AddCharacterAsync(CampaignWorld.DmId, "Npc");
    await world.As(CampaignWorld.AliceId).Members.AttachAsync(id, thorin);
    await world.As(CampaignWorld.AliceId).Members.AttachAsync(id, second);
    await world.As(CampaignWorld.DmId).Members.AttachAsync(id, dmCharacter);

    IReadOnlyList<CampaignMemberInfo> members = await world.As(CampaignWorld.BobId).Members.ListAsync(id);

    Assert.Equal([CampaignRoleEnum.Dm, CampaignRoleEnum.Player, CampaignRoleEnum.Player], members.Select(entry => entry.Role));
    Assert.Equal(["Npc"], members[0].Characters.Select(entry => entry.Name));
    Assert.Equal(["Balin", "Thorin"], members.Single(entry => entry.UserId == CampaignWorld.AliceId).Characters.Select(entry => entry.Name));
    Assert.Empty(members.Single(entry => entry.UserId == CampaignWorld.BobId).Characters);
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Members.ListAsync(id));
  }

  #endregion

  #region Characters

  [Fact]
  public async Task AttachAndDetachOwnCharactersAlsoSeveralAndSeveralCampaigns()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid first = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    Guid second = await world.CreateCampaignAsync(CampaignStatusEnum.Draft, CampaignWorld.AliceId);
    Guid thorin = await world.AddCharacterAsync(CampaignWorld.AliceId, "Thorin");
    Guid balin = await world.AddCharacterAsync(CampaignWorld.AliceId, "Balin");
    IMemberService members = world.As(CampaignWorld.AliceId).Members;

    await members.AttachAsync(first, thorin);
    await members.AttachAsync(first, thorin);
    await members.AttachAsync(first, balin);
    await members.AttachAsync(second, thorin);

    Assert.Equal(2, (await members.CampaignsOfCharacterAsync(thorin)).Count);
    Assert.Single(await members.CampaignsOfCharacterAsync(balin));

    await members.DetachAsync(first, thorin);
    await members.DetachAsync(first, thorin);

    Assert.Equal(second, Assert.Single(await members.CampaignsOfCharacterAsync(thorin)).Id);
  }

  [Fact]
  public async Task NobodyAttachesAnotherUsersCharacter()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    Guid bobs = await world.AddCharacterAsync(CampaignWorld.BobId);

    await Assert.ThrowsAsync<CharacterNotFoundException>(() => world.As(CampaignWorld.AliceId).Members.AttachAsync(id, bobs));
    await Assert.ThrowsAsync<CharacterNotFoundException>(() => world.As(CampaignWorld.DmId).Members.AttachAsync(id, bobs));
    await Assert.ThrowsAsync<CharacterNotFoundException>(() => world.As(CampaignWorld.AliceId).Members.DetachAsync(id, bobs));
    await Assert.ThrowsAsync<CharacterNotFoundException>(() => world.As(CampaignWorld.AliceId).Members.CampaignsOfCharacterAsync(bobs));
  }

  [Fact]
  public async Task OutsidersCannotAttachAndArchivedCampaignsRefuseIt()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);
    Guid mine = await world.AddCharacterAsync(CampaignWorld.OutsiderId);
    Guid alices = await world.AddCharacterAsync(CampaignWorld.AliceId);

    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Members.AttachAsync(id, mine));

    await world.As(CampaignWorld.DmId).Campaigns.ArchiveAsync(id);
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Members.AttachAsync(id, alices));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Members.DetachAsync(id, alices));
  }

  #endregion

  #region Leaving and removing

  [Fact]
  public async Task LeavingKeepsTheCharactersDeletesPrivateNotesAndEndsTheAccess()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    Guid character = await world.AddCharacterAsync(CampaignWorld.AliceId);
    CampaignSuite alice = world.As(CampaignWorld.AliceId);
    await alice.Members.AttachAsync(id, character);
    await alice.PrivateNotes.AddAsync(id, "secret");
    StoryEntry entry = await world.As(CampaignWorld.DmId).Story.CreateAsync(id, new StoryEntryInput("Day"));
    await world.As(CampaignWorld.AliceId).Notes.AddAsync(id, entry.Id, "stays");
    await world.As(CampaignWorld.BobId).PrivateNotes.AddAsync(id, "bobs");

    await world.As(CampaignWorld.AliceId).Members.LeaveAsync(id);

    await using TableTopSheetsContext read = world.Read();
    Assert.True(await read.Characters.AnyAsync(entry => entry.Id == character));
    Assert.Empty(await read.CampaignCharacters.ToListAsync());
    Assert.Equal("bobs", Assert.Single(await read.PrivateNotes.ToListAsync()).Text);
    EntryNote kept = Assert.Single(await read.EntryNotes.Include(note => note.Author).ToListAsync());
    Assert.Equal("alice", kept.Author!.UserName);
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Story.ListAsync(id));
    Assert.Empty(await world.As(CampaignWorld.AliceId).Members.CampaignsOfCharacterAsync(character));
  }

  [Fact]
  public async Task TheDmRemovesAPlayerWithTheSameEffectOthersCannot()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    Guid character = await world.AddCharacterAsync(CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Members.AttachAsync(id, character);
    await world.As(CampaignWorld.AliceId).PrivateNotes.AddAsync(id, "secret");

    await Assert.ThrowsAsync<CampaignForbiddenException>(() => world.As(CampaignWorld.BobId).Members.RemoveAsync(id, CampaignWorld.AliceId));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.OutsiderId).Members.RemoveAsync(id, CampaignWorld.AliceId));
    await world.As(CampaignWorld.DmId).Members.RemoveAsync(id, CampaignWorld.AliceId);

    await using TableTopSheetsContext read = world.Read();
    Assert.True(await read.Characters.AnyAsync(entry => entry.Id == character));
    Assert.Empty(await read.CampaignCharacters.ToListAsync());
    Assert.Empty(await read.PrivateNotes.ToListAsync());
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.AliceId).Campaigns.GetAsync(id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.DmId).Members.RemoveAsync(id, CampaignWorld.AliceId));
  }

  [Fact]
  public async Task TheDmCannotLeaveOrBeRemoved()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Members.LeaveAsync(id));
    await Assert.ThrowsAsync<CampaignNotFoundException>(() => world.As(CampaignWorld.DmId).Members.RemoveAsync(id, CampaignWorld.DmId));
  }

  [Fact]
  public async Task LeavingAndRemovingAreRefusedWhileArchived()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Archived, CampaignWorld.AliceId);

    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.AliceId).Members.LeaveAsync(id));
    await Assert.ThrowsAsync<RuleViolationException>(() => world.As(CampaignWorld.DmId).Members.RemoveAsync(id, CampaignWorld.AliceId));
  }

  [Fact]
  public async Task LeavingOrBeingRemovedWithdrawsAHandoverOfferedToThePlayer()
  {
    await using CampaignWorld world = await CampaignWorld.CreateAsync();
    Guid id = await world.CreateCampaignAsync(CampaignStatusEnum.Active, CampaignWorld.AliceId, CampaignWorld.BobId);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.AliceId);
    await world.As(CampaignWorld.AliceId).Members.LeaveAsync(id);
    await world.As(CampaignWorld.DmId).Handover.ProposeAsync(id, CampaignWorld.BobId);

    await world.As(CampaignWorld.DmId).Members.RemoveAsync(id, CampaignWorld.BobId);

    await using TableTopSheetsContext read = world.Read();
    Assert.Empty(await read.HandoverProposals.ToListAsync());
  }

  #endregion
}
