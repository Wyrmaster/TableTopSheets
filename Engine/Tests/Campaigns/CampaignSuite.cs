using TableTopSheets.Engine.Campaigns;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;

namespace TableTopSheets.Engine.Tests.Campaigns;

/// <summary>
///   All campaign services for one user, on their own context like the services of one API request
/// </summary>
public sealed class CampaignSuite
{
  public CampaignSuite(TableTopSheetsContext context, Guid userId, TimeProvider time)
  {
    ICurrentUser user = new FixedUser(userId);
    ICampaignAccess access = new CampaignAccessService(context, user);
    this.Access = access;
    this.Campaigns = new CampaignService(context, access, user, time);
    this.Story = new StoryService(context, access, time);
    this.Notes = new NoteService(context, access, time);
    this.PrivateNotes = new PrivateNoteService(context, access, time);
    this.Invites = new InviteService(context, access, user, time);
    this.Members = new MemberService(context, access, user);
    this.Handover = new HandoverService(context, access, time);
    this.Account = new AccountService(context, user);
  }

  public ICampaignAccess Access { get; }

  public ICampaignService Campaigns { get; }

  public IStoryService Story { get; }

  public INoteService Notes { get; }

  public IPrivateNoteService PrivateNotes { get; }

  public IInviteService Invites { get; }

  public IMemberService Members { get; }

  public IHandoverService Handover { get; }

  public IAccountService Account { get; }

  private sealed record FixedUser(Guid UserId): ICurrentUser;
}
