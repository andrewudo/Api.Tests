using Newtonsoft.Json;

namespace API.Tests.Models
{
    internal sealed class ClientResponse
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("email")]
        public string Email { get; set; } = string.Empty;

        [JsonProperty("balance")]
        public int Balance { get; set; }
    }
}