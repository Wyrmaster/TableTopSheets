using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class CampaignInviteConfiguration: IEntityTypeConfiguration<CampaignInvite>
{
  public void Configure(EntityTypeBuilder<CampaignInvite> builder)
  {
    builder
      .Property(entity => entity.TokenHash)
      .HasMaxLength(64);
    builder
      .HasIndex(entity => entity.TokenHash)
      .IsUnique();
    builder.HasIndex(entity => entity.CampaignId);
  }
}
