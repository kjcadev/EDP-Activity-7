using MySql.Data.MySqlClient;
using OfficeOpenXml;
using OfficeOpenXml.Drawing;
using OfficeOpenXml.Drawing.Chart;
using OfficeOpenXml.Style;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ExcelPackage = OfficeOpenXml.ExcelPackage;


namespace codmeis
{
    public partial class ReportForm : Form
    {
        private DBConnection db = new DBConnection();

        public ReportForm()
        {
            InitializeComponent();
            LoadReportTypes();
            dgvReport.ScrollBars = ScrollBars.Both;
            dgvReport.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            OfficeOpenXml.ExcelPackage.License.SetNonCommercialPersonal("Your Full Name");

        }

        private void LoadReportTypes()
        {
            cmbReportType.Items.Clear();
            cmbReportType.Items.Add("Match Results Report");
            cmbReportType.Items.Add("Player Performance Report");
            cmbReportType.Items.Add("Program Rankings Report");
            cmbReportType.SelectedIndex = 0;
        }

        private void btnGenerate_Click(object sender, EventArgs e)
        {
            string selectedReport = cmbReportType.SelectedItem.ToString();
            string query = "";

            try
            {
                switch (selectedReport)
                {
                    case "Match Results Report":
                        query = @"SELECT 
                                    t.tournament_name AS 'Tournament',
                                    p1.program_code AS 'Program 1',
                                    p2.program_code AS 'Program 2',
                                    pw.program_code AS 'Winner',
                                    m.match_date AS 'Match Date'
                                 FROM matches m
                                 JOIN tournaments t ON m.tournament_id = t.tournament_id
                                 JOIN programs p1 ON m.program1_id = p1.program_id
                                 JOIN programs p2 ON m.program2_id = p2.program_id
                                 JOIN programs pw ON m.winning_program_id = pw.program_id
                                 ORDER BY m.match_date";
                        break;

                    case "Player Performance Report":
                        query = @"SELECT 
                                    p.gamer_tag AS 'Player Name',
                                    pr.program_code AS 'Program',
                                    ms.kills AS 'Kills',
                                    ms.deaths AS 'Deaths',
                                    ms.assists AS 'Assists',
                                    calculateKDA(ms.kills, ms.deaths, ms.assists) AS 'KDA'
                                 FROM match_stats ms
                                 JOIN players p ON ms.player_id = p.player_id
                                 JOIN programs pr ON p.program_id = pr.program_id
                                 ORDER BY calculateKDA(ms.kills, ms.deaths, ms.assists) DESC";
                        break;

                    case "Program Rankings Report":
                        query = @"SELECT 
                                    pr.program_code AS 'Program',
                                    COUNT(m.match_id) AS 'Total Wins'
                                 FROM programs pr
                                 LEFT JOIN matches m ON pr.program_id = m.winning_program_id
                                 GROUP BY pr.program_id
                                 ORDER BY COUNT(m.match_id) DESC";
                        break;
                }

                DataTable dt = db.ExecuteQuery(query);
                dgvReport.DataSource = dt;

                lblStatus.Text = $"Generated {dt.Rows.Count} records";
                btnExport.Enabled = dt.Rows.Count > 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Error generating report: {ex.Message}", "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void cmbReportType_SelectedIndexChanged(object sender, EventArgs e)
        {
            dgvReport.DataSource = null;
            btnExport.Enabled = false;
            lblStatus.Text = "Ready - Click Generate";
        }

        private void btnExport_Click(object sender, EventArgs e)
        {
            if (dgvReport.DataSource == null)
            {
                MessageBox.Show("Please generate a report first.", "Warning",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            SaveFileDialog saveDialog = new SaveFileDialog();
            saveDialog.Filter = "Excel Files|*.xlsx";
            saveDialog.FileName = $"{cmbReportType.SelectedItem}_{DateTime.Now:yyyyMMdd_HHmmss}.xlsx";

            if (saveDialog.ShowDialog() == DialogResult.OK)
            {
                ExportToExcel((DataTable)dgvReport.DataSource, saveDialog.FileName,
                             cmbReportType.SelectedItem.ToString());
            }
        }

        private void ExportToExcel(DataTable data, string filePath, string reportTitle)
        {
            try
            {
                using (ExcelPackage excelPackage = new ExcelPackage())
                {
                    ExcelWorksheet worksheet = excelPackage.Workbook.Worksheets.Add("Report");

                    // LOGO
                    int logoSizePx = 70;

                    string logoPath = Path.Combine(Application.StartupPath, "Resources", "logo.png");
                    if (File.Exists(logoPath))
                    {
                        var logo = worksheet.Drawings.AddPicture("Logo", new FileInfo(logoPath));
                        // Position at cell A1 (row 1, column 1)
                        logo.SetPosition(0, 0, 1, 0);
                        logo.SetSize(logoSizePx, logoSizePx);   // int values
                    }
                    else
                    {
                        worksheet.Cells["A1"].Value = "[LOGO]";
                        worksheet.Cells["A1"].Style.Font.Bold = true;
                    }

                    int startCol = 2; // header starts at column B

                    // HEADER
                    worksheet.Cells[1, startCol].Value = "CODM ESPORTS INFORMATION SYSTEM";
                    worksheet.Cells[1, startCol, 1, startCol + data.Columns.Count - 1].Merge = true;
                    worksheet.Cells[1, startCol].Style.Font.Name = "Impact";
                    worksheet.Cells[1, startCol].Style.Font.Bold = true;
                    worksheet.Cells[1, startCol].Style.Font.Size = 18;
                    worksheet.Cells[1, startCol].Style.Font.Color.SetColor(Color.Gold);
                    worksheet.Cells[1, startCol].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    // SUBTITLE
                    worksheet.Cells[2, startCol].Value = reportTitle;
                    worksheet.Cells[2, startCol, 2, startCol + data.Columns.Count - 1].Merge = true;
                    worksheet.Cells[2, startCol].Style.Font.Bold = true;
                    worksheet.Cells[2, startCol].Style.Font.Size = 14;
                    worksheet.Cells[2, startCol].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    // DATE
                    worksheet.Cells[3, startCol].Value = $"Generated on: {DateTime.Now:MMMM dd, yyyy}";
                    worksheet.Cells[3, startCol, 3, startCol + data.Columns.Count - 1].Merge = true;
                    worksheet.Cells[3, startCol].Style.Font.Size = 10;
                    worksheet.Cells[3, startCol].Style.Font.Italic = true;
                    worksheet.Cells[3, startCol].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;

                    // TABLE HEADERS
                    for (int i = 0; i < data.Columns.Count; i++)
                    {
                        worksheet.Cells[5, startCol + i].Value = data.Columns[i].ColumnName;
                        worksheet.Cells[5, startCol + i].Style.Font.Bold = true;
                        worksheet.Cells[5, startCol + i].Style.Font.Size = 10;
                        worksheet.Cells[5, startCol + i].Style.HorizontalAlignment = ExcelHorizontalAlignment.Center;
                        worksheet.Cells[5, startCol + i].Style.Fill.PatternType = ExcelFillStyle.Solid;
                        worksheet.Cells[5, startCol + i].Style.Fill.BackgroundColor.SetColor(Color.LightGray);
                    }

                    // DATA ROWS
                    for (int i = 0; i < data.Rows.Count; i++)
                        for (int j = 0; j < data.Columns.Count; j++)
                            worksheet.Cells[i + 6, startCol + j].Value = data.Rows[i][j].ToString();

                    
                    var dataRange = worksheet.Cells[6, startCol, data.Rows.Count + 5, startCol + data.Columns.Count - 1];
                    dataRange.Style.Font.Name = "Calibri";  
                    dataRange.Style.Font.Size = 10;

                    worksheet.Cells[worksheet.Dimension.Address].AutoFitColumns();

                    // SIGNATURE SECTION
                    int lastDataRowIndex = 5 + data.Rows.Count;
                    int currentRow = lastDataRowIndex + 3;

                    // Date
                    worksheet.Cells[currentRow, startCol].Value = "Date: _________________________";
                    currentRow += 3; 

                    // Prepared by
                    worksheet.Cells[currentRow, startCol].Value = "Prepared by:";
                    currentRow += 3;

                    var nameCell = worksheet.Cells[currentRow, startCol];
                    nameCell.Value = UserSession.FullName.ToUpper();
                    nameCell.Style.Font.Bold = true;
                    nameCell.Style.Font.UnderLine = true;
                    currentRow++;

                    worksheet.Cells[currentRow, startCol].Value = UserSession.UserRole;
                    currentRow += 3;

                    // Noted by
                    worksheet.Cells[currentRow, startCol].Value = "Noted by:";
                    currentRow += 3;

                    worksheet.Cells[currentRow, startCol].Value = "_______________________________";



                    //CHART SHEET
                    ExcelWorksheet chartSheet = excelPackage.Workbook.Worksheets.Add("Graph");

                    bool isNumericColumn = false;
                    if (data.Columns.Count >= 2 && data.Rows.Count > 0 && data.Rows[0][1] != null)
                    {
                        double dummy;
                        isNumericColumn = double.TryParse(data.Rows[0][1].ToString(), out dummy);
                    }

                    if (isNumericColumn && data.Rows.Count > 0)
                    {
                        for (int i = 0; i < data.Rows.Count && i < 20; i++)
                        {
                            chartSheet.Cells[i + 1, 1].Value = data.Rows[i][0].ToString();
                            double numericValue;
                            if (double.TryParse(data.Rows[i][1].ToString(), out numericValue))
                                chartSheet.Cells[i + 1, 2].Value = numericValue;
                            else
                                chartSheet.Cells[i + 1, 2].Value = 0;
                        }

                        var chart = chartSheet.Drawings.AddChart("PerformanceChart", eChartType.ColumnClustered);
                        chart.SetSize(700, 450);
                        chart.SetPosition(50, 0, 50, 0);
                        chart.Title.Text = reportTitle;
                        int lastDataRow = Math.Min(data.Rows.Count, 20);
                        var series = chart.Series.Add(chartSheet.Cells[1, 2, lastDataRow, 2], chartSheet.Cells[1, 1, lastDataRow, 1]);
                        series.Header = "Value";
                    }
                    else
                    {
                        chartSheet.Cells["A1"].Value = "No numeric data available for chart.";
                        chartSheet.Cells["A1"].Style.Font.Bold = true;
                    }

                    // Save file
                    FileInfo excelFile = new FileInfo(filePath);
                    excelPackage.SaveAs(excelFile);
                }

                MessageBox.Show($"Report exported successfully!\n\n{filePath}", "Export Complete", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Export error: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // HELPER: Convert column number to Excel letter (1=A, 2=B, 27=AA)
        private string GetExcelColumnName(int columnNumber)
        {
            string columnName = "";
            while (columnNumber > 0)
            {
                int remainder = (columnNumber - 1) % 26;
                columnName = (char)('A' + remainder) + columnName;
                columnNumber = (columnNumber - 1) / 26;
            }
            return columnName;
        }

        private void btnClear_Click(object sender, EventArgs e)
        {
            dgvReport.DataSource = null;
            lblStatus.Text = "Cleared - Select a report and click Generate";
            btnExport.Enabled = false;
        }


        private void dgvReport_CellContentClick_1(object sender, DataGridViewCellEventArgs e)
        {

        }

        private void label1_Click(object sender, EventArgs e)
        {

        }

        private void picLogo_Click(object sender, EventArgs e)
        {

        }

        private void lblStatus_Click(object sender, EventArgs e)
        {

        }

        private void label2_Click(object sender, EventArgs e)
        {

        }

    }
}
