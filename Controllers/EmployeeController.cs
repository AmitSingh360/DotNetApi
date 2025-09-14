using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Npgsql;
using System.Text.Json;
using WebApplication1.Model;

namespace MyApp.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class EmployeeController : ControllerBase
    {
        private readonly IConfiguration _configuration;

        public EmployeeController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        // get all employee list
        [HttpGet]
        public JsonResult GetData()
        {
            string connString = _configuration.GetConnectionString("PostgresCon");
            var employees = new List<Employees>();

            using (var conn = new NpgsqlConnection(connString))
            {
                conn.Open();
                string query = "SELECT id, name, email, salary FROM Employees";

                using (var cmd = new NpgsqlCommand(query, conn))
                using (var reader = cmd.ExecuteReader())
                {
                    while (reader.Read())
                    {
                        employees.Add(new Employees
                        {
                            id = reader.GetInt64(0),      // use GetInt64 for bigint
                            name = reader.GetString(1),
                            email = reader.GetString(2),
                            salary = reader.GetInt64(3)   // use GetInt64 for bigint
                        });
                    }
                }
            }

            return new JsonResult(employees);
        }

        // create a new employee
        [HttpPost]
        public JsonResult Post(Employees emp)
        {
            string connString = _configuration.GetConnectionString("PostgresCon");
            Employees insertedEmployee = null;

            using (var conn = new NpgsqlConnection(connString))
            {
                conn.Open();

                // Use RETURNING * to get inserted row back
                string query = @"INSERT INTO employees (id,name, email, salary) 
                         VALUES (@id,@name, @email, @salary) 
                         RETURNING id, name, email, salary;";

                using (var cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("id", emp.id);
                    cmd.Parameters.AddWithValue("name", emp.name);
                    cmd.Parameters.AddWithValue("email", emp.email);
                    cmd.Parameters.AddWithValue("salary", emp.salary);

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            insertedEmployee = new Employees
                            {
                                id = reader.GetInt64(0),
                                name = reader.GetString(1),
                                email = reader.GetString(2),
                                salary = reader.GetInt64(3)
                            };
                        }
                    }
                }
            }

            return new JsonResult(insertedEmployee);
        }

        // delete an existing employee
        [HttpDelete("{id}")]
        public JsonResult Delete(long id)
        {
            string connString = _configuration.GetConnectionString("PostgresCon");
            int rowsAffected = 0;

            using (var conn = new NpgsqlConnection(connString))
            {
                conn.Open();
                string query = @"DELETE FROM employees WHERE id = @id";

                using (var cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    rowsAffected = cmd.ExecuteNonQuery();
                }
            }

            if (rowsAffected > 0)
                return new JsonResult(new { message = "Employee deleted successfully" });
            else
                return new JsonResult(new { message = "Employee not found" });
        }


        // update an existing employee
        [HttpPatch("{id}")]
        public JsonResult Patch(long id, JsonElement body)
        {
            string connString = _configuration.GetConnectionString("PostgresCon");
            Employees updatedEmployee = null;

            // Collect fields dynamically
            var updates = new List<string>();
            var parameters = new List<NpgsqlParameter>();

            if (body.TryGetProperty("name", out var nameProp))
            {
                updates.Add("name = @name");
                parameters.Add(new NpgsqlParameter("name", nameProp.GetString()));
            }
            if (body.TryGetProperty("email", out var emailProp))
            {
                updates.Add("email = @email");
                parameters.Add(new NpgsqlParameter("email", emailProp.GetString()));
            }
            if (body.TryGetProperty("salary", out var salaryProp))
            {
                updates.Add("salary = @salary");
                parameters.Add(new NpgsqlParameter("salary", salaryProp.GetInt64()));
            }

            if (updates.Count == 0)
                return new JsonResult(new { message = "No fields provided to update" });

            using (var conn = new NpgsqlConnection(connString))
            {
                conn.Open();

                string query = $@"
            UPDATE Employees
            SET {string.Join(", ", updates)}
            WHERE id = @id
            RETURNING id, name, email, salary;";

                using (var cmd = new NpgsqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("id", id);
                    cmd.Parameters.AddRange(parameters.ToArray());

                    using (var reader = cmd.ExecuteReader())
                    {
                        if (reader.Read())
                        {
                            updatedEmployee = new Employees
                            {
                                id = reader.GetInt64(0),
                                name = reader.GetString(1),
                                email = reader.GetString(2),
                                salary = reader.GetInt64(3)
                            };
                        }
                    }
                }
            }

            if (updatedEmployee != null)
                return new JsonResult(updatedEmployee);
            else
                return new JsonResult(new { message = "Employee not found" });
        }


    }
}
