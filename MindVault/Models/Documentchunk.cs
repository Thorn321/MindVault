using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace MindVault.Models;

[Table("documentchunk")]
[Index("DocumentId", Name = "DocumentId")]
public partial class Documentchunk
{
    [Key]
    public int Id { get; set; }

    public int DocumentId { get; set; }

    public int ChunkIndex { get; set; }

    [Column(TypeName = "text")]
    public string Content { get; set; } = null!;

    [Column(TypeName = "text")]
    public string? Embedding { get; set; }

    [ForeignKey("DocumentId")]
    [InverseProperty("Documentchunks")]
    public virtual Document Document { get; set; } = null!;
}
