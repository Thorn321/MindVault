using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MindVault.Models;

[Table("note")]
[Index("FolderId", Name = "FolderId")]
[Index("UserId", Name = "IX_Note_UserId")]
public partial class Note
{
    [Key]
    public int Id { get; set; }

    [StringLength(255)]
    public string Title { get; set; } = null!;

    [Column(TypeName = "text")]
    public string? Content { get; set; }

    public int? FolderId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime UpdatedAt { get; set; }

    public int? UserId { get; set; }

    [ForeignKey("FolderId")]
    [InverseProperty("Notes")]
    public virtual Folder? Folder { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Notes")]
    public virtual User? User { get; set; }

    [ForeignKey("NoteId")]
    [InverseProperty("Notes")]
    public virtual ICollection<Category> Categories { get; set; } = new List<Category>();
}
