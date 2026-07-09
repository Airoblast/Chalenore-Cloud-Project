using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using RestSharp;
using SharedModels.Model;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HeroHubBlazor.Components.Data
{
    public class RbacService
    {
        private readonly IConfiguration _configuration;
        private readonly ProtectedLocalStorage _localStorage;
        private readonly string _serverUrl;

        public RbacService(IConfiguration configuration, ProtectedLocalStorage localStorage)
        {
            _configuration = configuration;
            _localStorage = localStorage;
            _serverUrl = _configuration["SiteConfiguration:RESTConnection"];
        }

        private async Task<string> GetTokenAsync()
        {
            try
            {
                var session = await _localStorage.GetAsync<LoginResponceModel>("sessionState");
                return session.Success && session.Value != null ? session.Value.Token : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private async Task<RestClient> CreateClientAsync(string relativePath)
        {
            var options = new RestClientOptions(_serverUrl + relativePath);
            var client = new RestClient(options);
            return client;
        }

        private async Task<RestRequest> CreateRequestAsync(Method method = Method.Get)
        {
            var request = new RestRequest("", method);
            string token = await GetTokenAsync();
            if (!string.IsNullOrEmpty(token))
            {
                request.AddHeader("Authorization", "Bearer " + token);
            }
            request.AddHeader("accept", "application/json");
            return request;
        }

        public async Task<List<string>> GetRolesAsync()
        {
            var client = await CreateClientAsync("api/Rbac/Roles");
            var request = await CreateRequestAsync();
            try
            {
                var response = await client.GetAsync(request);
                return JsonConvert.DeserializeObject<List<string>>(response.Content) ?? new List<string>();
            }
            catch
            {
                return new List<string>();
            }
        }

        public async Task<List<MenuItemDto>> GetAllMenuItemsAsync()
        {
            var client = await CreateClientAsync("api/Rbac/Menu/All");
            var request = await CreateRequestAsync();
            try
            {
                var response = await client.GetAsync(request);
                return JsonConvert.DeserializeObject<List<MenuItemDto>>(response.Content) ?? new List<MenuItemDto>();
            }
            catch
            {
                return new List<MenuItemDto>();
            }
        }

        public async Task<List<MenuItemDto>> GetAuthorizedMenuAsync()
        {
            var client = await CreateClientAsync("api/Rbac/Menu/Authorized");
            var request = await CreateRequestAsync();
            try
            {
                var response = await client.GetAsync(request);
                return JsonConvert.DeserializeObject<List<MenuItemDto>>(response.Content) ?? new List<MenuItemDto>();
            }
            catch
            {
                return new List<MenuItemDto>();
            }
        }

        public async Task<long> CreateMenuItemAsync(MenuItemDto item)
        {
            var client = await CreateClientAsync("api/Rbac/Menu");
            var request = await CreateRequestAsync(Method.Post);
            request.AddJsonBody(item);
            try
            {
                var response = await client.ExecuteAsync(request);
                return response.IsSuccessful ? JsonConvert.DeserializeObject<long>(response.Content) : 0;
            }
            catch
            {
                return 0;
            }
        }

        public async Task<bool> UpdateMenuItemAsync(MenuItemDto item)
        {
            var client = await CreateClientAsync("api/Rbac/Menu");
            var request = await CreateRequestAsync(Method.Put);
            request.AddJsonBody(item);
            try
            {
                var response = await client.ExecuteAsync(request);
                return response.IsSuccessful && JsonConvert.DeserializeObject<bool>(response.Content);
            }
            catch
            {
                return false;
            }
        }

        public async Task<bool> DeleteMenuItemAsync(long id)
        {
            var client = await CreateClientAsync($"api/Rbac/Menu/{id}");
            var request = await CreateRequestAsync(Method.Delete);
            try
            {
                var response = await client.ExecuteAsync(request);
                return response.IsSuccessful && JsonConvert.DeserializeObject<bool>(response.Content);
            }
            catch
            {
                return false;
            }
        }

        public async Task<List<ReportAdminListDto>> GetAllReportsAsync()
        {
            var client = await CreateClientAsync("api/Rbac/Reports/All");
            var request = await CreateRequestAsync();
            try
            {
                var response = await client.GetAsync(request);
                return JsonConvert.DeserializeObject<List<ReportAdminListDto>>(response.Content) ?? new List<ReportAdminListDto>();
            }
            catch
            {
                return new List<ReportAdminListDto>();
            }
        }

        public async Task<RbacPermissionsDto> GetPermissionsAsync(string role)
        {
            var client = await CreateClientAsync($"api/Rbac/Permissions?role={Uri.EscapeDataString(role)}");
            var request = await CreateRequestAsync();
            try
            {
                var response = await client.GetAsync(request);
                return JsonConvert.DeserializeObject<RbacPermissionsDto>(response.Content) ?? new RbacPermissionsDto { Role = role };
            }
            catch
            {
                return new RbacPermissionsDto { Role = role };
            }
        }

        public async Task<bool> SavePermissionsAsync(RbacSavePermissionsDto dto)
        {
            var client = await CreateClientAsync("api/Rbac/Permissions");
            var request = await CreateRequestAsync(Method.Post);
            request.AddJsonBody(dto);
            try
            {
                var response = await client.ExecuteAsync(request);
                return response.IsSuccessful && JsonConvert.DeserializeObject<bool>(response.Content);
            }
            catch
            {
                return false;
            }
        }
    }
}
