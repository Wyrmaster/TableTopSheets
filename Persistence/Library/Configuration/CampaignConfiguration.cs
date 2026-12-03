using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class CampaignConfiguration: IEntityTypeConfiguration<Campaign>
{
  public void Configure(EntityTypeBuilder<Campaign> builder)
  {
    builder.HasIndex(entity => entity.DmUserId);
    builder
      .HasOne(entity => entity.Dm)
      .WithMany()
      .HasForeignKey(entity => entity.DmUserId)
      .OnDelete(DeleteBehavior.Restrict);
    builder
      .HasMany(entity => entity.Members)
      .WithOne(entity => entity.Campaign)
      .HasForeignKey(entity => entity.CampaignId)
      .OnDelete(DeleteBehavior.Cascade);
    builder
      .HasMany(entity => entity.Characters)
      .WithOne(entity => entity.Campaign)
      .HasForeignKey(entity => entity.CampaignId)
      .OnDelete(DeleteBehavior.Cascade);
    builder
      .HasMany(entity => entity.Entries)
      .WithOne(entity => entity.Campaign)
      .HasForeignKey(entity => entity.CampaignId)
      .OnDelete(DeleteBehavior.Cascade);
    builder
      .HasMany(entity => entity.PrivateNotes)
      .WithOne(entity => entity.Campaign)
      .HasForeignKey(entity => entity.CampaignId)
      .OnDelete(DeleteBehavior.Cascade);
    builder
      .HasMany(entity => entity.Invites)
      .WithOne(entity => entity.Campaign)
      .HasForeignKey(entity => entity.CampaignId)
      .OnDelete(DeleteBehavior.Cascade);
    builder
      .HasOne(entity => entity.Proposal)
      .WithOne(entity => entity.Campaign)
      .HasForeignKey<HandoverProposal>(entity => entity.CampaignId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
