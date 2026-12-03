using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TableTopSheets.Persistence.Entity.Campaigns;

namespace TableTopSheets.Persistence.Configuration;

public class EntryNoteConfiguration: IEntityTypeConfiguration<EntryNote>
{
  public void Configure(EntityTypeBuilder<EntryNote> builder)
  {
    builder.HasIndex(entity => entity.StoryEntryId);
    builder.HasIndex(entity => entity.AuthorId);
    builder
      .HasOne(entity => entity.Author)
      .WithMany()
      .HasForeignKey(entity => entity.AuthorId)
      .OnDelete(DeleteBehavior.Cascade);
  }
}
