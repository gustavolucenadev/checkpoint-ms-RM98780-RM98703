using cp01_ms.model;
using Dapper;
using Microsoft.AspNetCore.Mvc;
using MySqlConnector;
using Newtonsoft.Json;
using StackExchange.Redis;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace cp01_ms.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class HomeController : ControllerBase
    {
        private readonly IDatabase _redisDb;
        private readonly string _redisKey = "get-users";
        private readonly string _mysqlConnectionString = "Server=localhost;Database=fiap;User=root;Password=123";

        public HomeController()
        {
            var redis = ConnectionMultiplexer.Connect("localhost:6379");
            _redisDb = redis.GetDatabase();
        }

        [HttpGet]
        public async Task<IActionResult> Get()
        {
            try
            {
                // 1. Tenta pegar do cache
                string cachedUsers = await _redisDb.StringGetAsync(_redisKey);

                if (!string.IsNullOrEmpty(cachedUsers))
                {
                    var usersFromCache = JsonConvert.DeserializeObject<List<Usuario>>(cachedUsers);
                    return Ok(usersFromCache);
                }

                // 2. Busca no MySQL
                using (var connection = new MySqlConnection(_mysqlConnectionString))
                {
                    await connection.OpenAsync();

                    string sql = "SELECT id, nome, email, ultimo_acesso AS UltimoAcesso FROM users;";
                    var users = await connection.QueryAsync<Usuario>(sql);

                    // 3. Salva no cache
                    var userJson = JsonConvert.SerializeObject(users);
                    await _redisDb.StringSetAsync(_redisKey, userJson, TimeSpan.FromMinutes(15));

                    return Ok(users);
                }
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Erro interno: {ex.Message}");
            }
        }
    }
}
