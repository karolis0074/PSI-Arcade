using System.ComponentModel.DataAnnotations;
using SportMatch.API.Models;

namespace SportMatch.API.DataTransferObjects.Requests;

public record SendMessageRequest(
    [Required]
    [StringLength(GameMessage.MaxTextLength)]
    string Text
);
