using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class CampaignMemberConfiguration: IEntityTypeConfiguration<CampaignMember>
{
  public void Configure(EntityTypeBuilder<CampaignMember> builder)
  {
    builder
      .HasIndex(entity => new { entity.CampaignId, entity.UserId })
      .IsUnique();
    builder.HasIndex(entity => entity.UserId);
    builder
      .HasOne(entity => entity.User)
      .WithMany()
      .HasForeignKey(entity => entity.UserId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
