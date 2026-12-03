using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class StoryEntryConfiguration: IEntityTypeConfiguration<StoryEntry>
{
  public void Configure(EntityTypeBuilder<StoryEntry> builder)
  {
    builder.HasIndex(entity => entity.CampaignId);
    builder
      .HasMany(entity => entity.Notes)
      .WithOne(entity => entity.StoryEntry)
      .HasForeignKey(entity => entity.StoryEntryId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
