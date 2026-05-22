using System;
using System.Data;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using MySql.Data.MySqlClient;

namespace codmeis
{
    public class DBConnection
    {
        // Connection string for phpMyAdmin / XAMPP
        private string connectionString = "Server=localhost;Port=3306;Database=codm_esports_db;Uid=root;Pwd=;";
        private MySqlConnection connection;
        
        public DBConnection()
        {
            connection = new MySqlConnection(connectionString);
        }
        
        public MySqlConnection GetConnection()
        {
            return connection;
        }
        
        // For SELECT queries - returns data
        public DataTable ExecuteQuery(string query, MySqlParameter[] parameters = null)
        {
            DataTable dt = new DataTable();
            try
            {
                connection.Open();
                MySqlCommand cmd = new MySqlCommand(query, connection);
                if (parameters != null)
                    cmd.Parameters.AddRange(parameters);
                
                MySqlDataAdapter adapter = new MySqlDataAdapter(cmd);
                adapter.Fill(dt);
            }
            catch (Exception ex)
            {
                throw new Exception("Database Error: " + ex.Message);
            }
            finally
            {
                if (connection.State == ConnectionState.Open)
                    connection.Close();
            }
            return dt;
        }
        
        // For INSERT, UPDATE, DELETE queries - returns number of affected rows
        public int ExecuteNonQuery(string query, MySqlParameter[] parameters = null)
        {
            int rowsAffected = 0;
            try
            {
                connection.Open();
                MySqlCommand cmd = new MySqlCommand(query, connection);
                if (parameters != null)
                    cmd.Parameters.AddRange(parameters);
                
                rowsAffected = cmd.ExecuteNonQuery();
            }
            catch (Exception ex)
            {
                throw new Exception("Database Error: " + ex.Message);
            }
            finally
            {
                if (connection.State == ConnectionState.Open)
                    connection.Close();
            }
            return rowsAffected;
        }
    }
}
