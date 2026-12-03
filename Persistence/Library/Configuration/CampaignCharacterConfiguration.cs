using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class CampaignCharacterConfiguration: IEntityTypeConfiguration<CampaignCharacter>
{
  public void Configure(EntityTypeBuilder<CampaignCharacter> builder)
  {
    builder
      .HasIndex(entity => new { entity.CampaignId, entity.CharacterId })
      .IsUnique();
    builder.HasIndex(entity => entity.CharacterId);
    builder
      .HasOne(entity => entity.Character)
      .WithMany()
      .HasForeignKey(entity => entity.CharacterId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
