using System;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using NUnit.Framework;
using API.Tests.Models;

namespace API.Tests.Tests
{
    [TestFixture]
    public sealed class ClientApiTests
    {
        private HttpClient _httpClient = null!;
        private string _baseUrl = null!;
        private string _clientEndpoint = null!;

        [OneTimeSetUp]
        public void OneTimeSetUp()
        {
            var config = new ConfigurationBuilder()
                .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
                .Build();

            _baseUrl = config["Api:BaseUrl"] ?? throw new InvalidOperationException("BaseUrl not configured");
            _clientEndpoint = config["Api:ClientEndpoint"] ?? throw new InvalidOperationException("ClientEndpoint not configured");

            _httpClient = new HttpClient
            {
                BaseAddress = new Uri(_baseUrl)
            };
        }

        [OneTimeTearDown]
        public void OneTimeTearDown()
        {
            _httpClient.Dispose();
        }

        [Test]
        public async Task HappyPath()
        {
            // Arrange
            var request = new ClientRequest
            {
                Name = "Andrew", // means correct name
                Email = "andry@gmail.com", // means correct email
                Balance = 150 // means correct balance
            };
            await AssertsAreEqual(request, HttpStatusCode.OK);
        }

        [Test]
        public async Task MissingName()
        {
            var request = new ClientRequest {Email = "andry1@gmail.com", Balance = 150 };
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when required fields are missing");
        }

        [Test]
        public async Task MissingEmail()
        {
            var request = new ClientRequest { Name = "Andrew1", Balance = 150 };
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when required fields are missing");
        }

        [Test]
        public async Task MissingBalance()
        {
            var request = new ClientRequest { Name = "Andrew2", Email = "andry2@gmail.com" };
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when required fields are missing");
        }

        [Test]
        public async Task IncorrectName()
        {
            var request = new ClientRequest { Name = "_dfgh45$&*@!#", Email = "andry3@gmail.com", Balance = 150 };
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when Name is not correct");
        }

        [Test]
        public async Task IncorrectEmail()
        {
            var request = new ClientRequest { Name = "Andrew3", Email = "invalid_email", Balance = 150 };
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when Email is not correct");
        }

        [Test]
        public async Task IncorrectBalance()
        {
            var request = new ClientRequest { Name = "Andrew4", Email = "andry4@gmail.com", Balance = -1 };
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when Balance is not correct");
        }

        [Test]
        public async Task DuplicatedAccount()
        {
            var request = new ClientRequest { Name = "Andrew5", Email = "andry5@gmail.com", Balance = 150 };
            await AssertsAreEqual(request, HttpStatusCode.OK);
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when account already exist");
        }

        [Test]
        public async Task MaxLength()
        {
            var request = new ClientRequest 
            {   
                Name = "Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6 Andrew6",
                Email = "andry6@gmail.com", 
                Balance = 150 
            };
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when Name length exceed");
        }

        [Test]
        public async Task ConcurrentRequests()
        {
            var requests = Enumerable.Range(7, 17)
                .Select(i => new ClientRequest
                {
                    Name = $"Andrew{i}",
                    Email = $"Andrew{i}@gmail.com",
                    Balance = 150
                })
                .ToArray();

            var tasks = requests.Select(r => AssertsAreEqual(r, HttpStatusCode.OK)).ToArray();
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }

        [Test]
        public async Task EmptyRequest()
        {
            var request = new ClientRequest();
            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when request body is empty");
        }

        [Test]
        public async Task SqlInjectionInName()
        {
            var request = new ClientRequest
            {
                Name = "Andrew18'); DROP TABLE Clients;",
                Email = "andrew18@gmail.com",
                Balance = 100
            };

            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when Name contains SQL injection attempt");
        }

        [Test]
        public async Task SqlInjectionInEmail()
        {
            var request = new ClientRequest
            {
                Name = "Andrew19",
                Email = "andrew19'); DROP TABLE Clients;--@gmail.com",
                Balance = 100
            };

            await AssertAreNotEqual(request, HttpStatusCode.OK, "expected non-200 when Email contains SQL injection attempt");
        }

        private async Task AssertAreNotEqual(ClientRequest request, HttpStatusCode expected, string message)
        {
            var json = JsonConvert.SerializeObject(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");
            using var response = await _httpClient.PostAsync(_clientEndpoint, content).ConfigureAwait(false);
            Assert.AreNotEqual(HttpStatusCode.OK, response.StatusCode, message);
        }

        private async Task AssertsAreEqual(ClientRequest request, HttpStatusCode expected)
        {
            var json = JsonConvert.SerializeObject(request);
            using var content = new StringContent(json, Encoding.UTF8, "application/json");

            // Act
            using var response = await _httpClient.PostAsync(_clientEndpoint, content).ConfigureAwait(false);

            // Assert status code
            Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, "expected HTTP 200 OK");

            var responseContent = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            Assert.IsNotNull(responseContent, "response body should not be null or empty");

            var clientResponse = JsonConvert.DeserializeObject<ClientResponse>(responseContent);
            Assert.IsNotNull(clientResponse, "response JSON could not be deserialized to ClientResponse");

            // Validate response body fields match request and id is present
            Assert.AreEqual(request.Name, clientResponse!.Name, "name should match");
            Assert.AreEqual(request.Email, clientResponse.Email, "email should match");
            Assert.AreEqual(request.Balance, clientResponse.Balance, "balance should match");
            Assert.That(clientResponse.Id, Is.TypeOf<int>(), "id should be an integer");
        }
    }
}