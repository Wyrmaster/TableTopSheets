using System.Runtime.ExceptionServices;
using Microsoft.EntityFrameworkCore;
using TableTopSheets.Engine.Services;
using TableTopSheets.Persistence;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Engine.Campaigns;

/// <inheritdoc />
public sealed class HandoverService(TableTopSheetsContext context, ICampaignAccess access, TimeProvider time): IHandoverService
{
  #region DM

  /// <inheritdoc />
  public async Task ProposeAsync(Guid campaignId, Guid toUserId, CancellationToken cancellationToken = default)
  {
    CampaignAccess found = await access.RequireDmAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    if (toUserId == found.UserId)
    {
      throw new RuleViolationException("The DM role cannot be handed to yourself");
    }

    if (!await context.CampaignMembers.AnyAsync(entry => entry.CampaignId == campaignId && entry.UserId == toUserId, cancellationToken))
    {
      throw new RuleViolationException("The DM role can only be handed to a player of the campaign");
    }

    if (await context.HandoverProposals.AnyAsync(entry => entry.CampaignId == campaignId, cancellationToken))
    {
      throw new RuleViolationException("A handover is already pending");
    }

    context.HandoverProposals.Add(new HandoverProposal
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      ToUserId = toUserId,
      CreatedAt = time.GetUtcNow().UtcDateTime,
    });
    try
    {
      await context.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateException failure)
    {
      // two offers at once: the unique index on the campaign let only one through; any other failure is not ours to explain
      context.ChangeTracker.Clear();
      if (!await context.HandoverProposals.AnyAsync(entry => entry.CampaignId == campaignId, cancellationToken))
      {
        ExceptionDispatchInfo.Capture(failure).Throw();
      }

      throw new RuleViolationException("A handover is already pending");
    }
  }

  /// <inheritdoc />
  public async Task WithdrawAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    await access.RequireDmAsync(campaignId, cancellationToken);
    context.HandoverProposals.Remove(await this.LoadProposalAsync(campaignId, cancellationToken));
    await this.SaveAsync(cancellationToken);
  }

  #endregion

  #region Proposed player

  /// <inheritdoc />
  public async Task AcceptAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    (CampaignAccess found, HandoverProposal proposal) = await this.LoadAnswerAsync(campaignId, cancellationToken);
    access.RequireWritable(found);
    Campaign campaign = found.Campaign;
    CampaignMember newDm = await context.CampaignMembers
      .SingleAsync(entry => entry.CampaignId == campaignId && entry.UserId == found.UserId, cancellationToken);

    context.CampaignMembers.Remove(newDm);
    context.CampaignMembers.Add(new CampaignMember
    {
      Id = Guid.NewGuid(),
      CampaignId = campaignId,
      UserId = campaign.DmUserId,
      JoinedAt = time.GetUtcNow().UtcDateTime,
    });
    campaign.DmUserId = found.UserId;
    await InviteRevocation.RevokeOpenAsync(context, campaignId, time.GetUtcNow().UtcDateTime, cancellationToken);
    context.HandoverProposals.Remove(proposal);
    await this.SaveAsync(cancellationToken);
  }

  /// <inheritdoc />
  public async Task DeclineAsync(Guid campaignId, CancellationToken cancellationToken = default)
  {
    (_, HandoverProposal proposal) = await this.LoadAnswerAsync(campaignId, cancellationToken);
    context.HandoverProposals.Remove(proposal);
    await this.SaveAsync(cancellationToken);
  }

  /// <summary>
  ///   The proposal of a campaign, for the player it is addressed to; everybody else is refused
  /// </summary>
  private async Task<(CampaignAccess Found, HandoverProposal Proposal)> LoadAnswerAsync(Guid campaignId, CancellationToken cancellationToken)
  {
    CampaignAccess found = await access.RequireMemberAsync(campaignId, cancellationToken);
    HandoverProposal proposal = await this.LoadProposalAsync(campaignId, cancellationToken);
    return proposal.ToUserId == found.UserId
      ? (found, proposal)
      : throw new CampaignForbiddenException("The handover is offered to someone else");
  }

  /// <summary>
  ///   Saves the change; when a parallel request answered the proposal first the row is gone (concurrency exception), which
  ///   is reported like any other answer to a proposal that doesn't exist
  /// </summary>
  private async Task SaveAsync(CancellationToken cancellationToken)
  {
    try
    {
      await context.SaveChangesAsync(cancellationToken);
    }
    catch (DbUpdateConcurrencyException)
    {
      throw new RuleViolationException("No handover is pending");
    }
  }

  private async Task<HandoverProposal> LoadProposalAsync(Guid campaignId, CancellationToken cancellationToken)
    => await context.HandoverProposals.SingleOrDefaultAsync(entry => entry.CampaignId == campaignId, cancellationToken)
       ?? throw new RuleViolationException("No handover is pending");

  #endregion
}
