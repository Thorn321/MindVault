using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MindVault.Models;

[Table("document")]
[Index("FolderId", Name = "FolderId")]
[Index("UserId", Name = "IX_Document_UserId")]
public partial class Document
{
    [Key]
    public int Id { get; set; }

    [StringLength(255)]
    public string Name { get; set; } = null!;

    [StringLength(1000)]
    public string FilePath { get; set; } = null!;

    [StringLength(50)]
    public string? FileType { get; set; }

    public long? FileSize { get; set; }

    public int? FolderId { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime CreatedAt { get; set; }

    [Column(TypeName = "datetime")]
    public DateTime UpdatedAt { get; set; }

    public int? UserId { get; set; }

    [InverseProperty("Document")]
    public virtual ICollection<Documentchunk> Documentchunks { get; set; } = new List<Documentchunk>();

    [ForeignKey("FolderId")]
    [InverseProperty("Documents")]
    public virtual Folder? Folder { get; set; }

    [ForeignKey("UserId")]
    [InverseProperty("Documents")]
    public virtual User? User { get; set; }

    [ForeignKey("DocumentId")]
    [InverseProperty("Documents")]
    public virtual ICollection<Category> Categories { get; set; } = new List<Category>();
}
