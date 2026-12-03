using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class HandoverProposalConfiguration: IEntityTypeConfiguration<HandoverProposal>
{
  public void Configure(EntityTypeBuilder<HandoverProposal> builder)
  {
    builder
      .HasIndex(entity => entity.CampaignId)
      .IsUnique();
    builder.HasIndex(entity => entity.ToUserId);
    builder
      .HasOne(entity => entity.ToUser)
      .WithMany()
      .HasForeignKey(entity => entity.ToUserId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
