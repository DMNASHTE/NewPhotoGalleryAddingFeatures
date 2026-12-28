
using MySql.Data.MySqlClient;
using SmartPhotoGallery;
using System;
using System.Configuration;
using System.Data;
using System.Globalization;
using System.Text;
using System.Web;

public partial class Default : System.Web.UI.Page
{
    private string ConnectionString
    {
        get
        {
            ConnectionStringSettings settings =
                ConfigurationManager.ConnectionStrings["PhotoGalleryDb"];

            if (settings == null)
            {
                throw new Exception(
                    "PhotoGalleryDb connection string is missing in Web.config.");
            }

            return settings.ConnectionString;
        }
    }

    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            try
            {
                LoadYears();
                LoadMonths();

                lblMessage.Text =
                    "Select your search filters and click Search.";
            }
            catch (Exception ex)
            {
                ShowError(ex);
            }
        }
    }

    // LOAD YEAR DROPDOWN

    private void LoadYears()
    {
        ddlYear.Items.Clear();

        ddlYear.Items.Add(
            new System.Web.UI.WebControls.ListItem("All Years", "0"));

        string query = @"
            SELECT DISTINCT event_year
            FROM gallery_events
            ORDER BY event_year DESC";

        using (MySqlConnection con =
            new MySqlConnection(ConnectionString))
        using (MySqlCommand cmd = new MySqlCommand(query, con))
        {
            con.Open();

            using (MySqlDataReader reader = cmd.ExecuteReader())
            {
                while (reader.Read())
                {
                    string year = reader["event_year"].ToString();

                    ddlYear.Items.Add(
                        new System.Web.UI.WebControls.ListItem(
                            year, year));
                }
            }
        }
    }

    // LOAD MONTH DROPDOWN

    private void LoadMonths()
    {
        ddlMonth.Items.Clear();

        ddlMonth.Items.Add(
            new System.Web.UI.WebControls.ListItem("All Months", "0"));

        string[] months =
        {
            "January", "February", "March", "April",
            "May", "June", "July", "August",
            "September", "October", "November", "December"
        };

        for (int i = 0; i < months.Length; i++)
        {
            ddlMonth.Items.Add(
                new System.Web.UI.WebControls.ListItem(
                    months[i], (i + 1).ToString()));
        }
    }

    // GET THE FIRST EIGHT CHARACTERS OF THE EVENT FOLDER NAME.
    // EXAMPLE: 2026/10092026 AnnualFunction
    // RESULT: 10092026

    private string GetEventFolderDateSql()
    {
        return @"
            LEFT(
                SUBSTRING_INDEX(
                    REPLACE(e.event_path, CHAR(92), '/'),
                    '/',
                    -1
                ),
                8
            )";
    }

    // GET MONTH NUMBER FROM EVENT FOLDER DATE

    private string GetEventMonthSql()
    {
        return @"
            CASE
                WHEN " + GetEventFolderDateSql() + @" REGEXP '^[0-9]{8}$'
                THEN MONTH(
                    STR_TO_DATE(
                        " + GetEventFolderDateSql() + @",
                        '%d%m%Y'
                    )
                )
                ELSE NULL
            END AS event_month";
    }

    // COMMON EVENT FILTERS

    private void AddEventFilters(
        StringBuilder query,
        MySqlCommand cmd)
    {
        int year = Convert.ToInt32(ddlYear.SelectedValue);
        int month = Convert.ToInt32(ddlMonth.SelectedValue);

        string eventName = txtEvent.Text.Trim();

        // YEAR FILTER

        if (year > 0)
        {
            query.Append(" AND e.event_year = @year ");

            cmd.Parameters.AddWithValue("@year", year);
        }

        // EVENT NAME FILTER

        if (!string.IsNullOrEmpty(eventName))
        {
            query.Append(" AND e.event_name LIKE @event ");

            cmd.Parameters.AddWithValue(
                "@event", "%" + eventName + "%");
        }

        // MONTH FILTER USING ORIGINAL EVENT FOLDER DATE

        if (month > 0)
        {
            string folderDate = GetEventFolderDateSql();

            query.Append(@"
                AND " + folderDate + @" REGEXP '^[0-9]{8}$'

                AND MONTH(
                    STR_TO_DATE(
                        " + folderDate + @",
                        '%d%m%Y'
                    )
                ) = @month
            ");

            cmd.Parameters.AddWithValue("@month", month);
        }
    }

    // SEARCH EVENTS
    // SHOW FIRST PHOTO OF EACH EVENT

    private void SearchEvents()
    {
        DataTable dt = new DataTable();

        StringBuilder query = new StringBuilder();

        query.Append(@"
            SELECT
                e.event_id,
                e.event_year,
                e.event_name,
                p.photo_name,
                p.photo_path,
        ");

        query.Append(GetEventMonthSql());

        query.Append(@"

            FROM gallery_events e

            INNER JOIN gallery_photos p
                ON p.photo_id = (
                    SELECT MIN(p2.photo_id)
                    FROM gallery_photos p2
                    WHERE p2.event_id = e.event_id
                )

            WHERE 1 = 1
        ");

        using (MySqlConnection con =
            new MySqlConnection(ConnectionString))
        using (MySqlCommand cmd =
            new MySqlCommand("", con))
        {
            AddEventFilters(query, cmd);

            query.Append(@"
                ORDER BY e.event_year DESC, e.event_name
                LIMIT 500
            ");

            cmd.CommandText = query.ToString();

            using (MySqlDataAdapter adapter =
                new MySqlDataAdapter(cmd))
            {
                adapter.Fill(dt);
            }
        }

        PrepareResultData(dt);

        rptEvents.DataSource = dt;
        rptEvents.DataBind();

        pnlEvents.Visible = dt.Rows.Count > 0;

        if (dt.Rows.Count == 0)
        {
            lblMessage.Text =
                "No events found. Please change your search filters.";
        }
        else
        {
            lblMessage.Text =
                dt.Rows.Count +
                " event(s) found. Showing the first photo of each event.";
        }
    }

    // PERSON NAME / DESIGNATION SEARCH
    // SHOW ALL MATCHING PHOTOS

    private void SearchPersonPhotos()
    {
        DataTable dt = new DataTable();

        StringBuilder query = new StringBuilder();

        query.Append(@"
            SELECT DISTINCT
                p.photo_id,
                p.photo_name,
                p.photo_path,
                e.event_name,
                e.event_year,
        ");

        query.Append(GetEventMonthSql());

        query.Append(@"

            FROM gallery_photos p

            INNER JOIN gallery_events e
                ON p.event_id = e.event_id

            WHERE 1 = 1
        ");

        using (MySqlConnection con =
            new MySqlConnection(ConnectionString))
        using (MySqlCommand cmd =
            new MySqlCommand("", con))
        {
            // APPLY YEAR, EVENT AND MONTH FILTERS

            AddEventFilters(query, cmd);

            // PERSON FACE MATCH FILTER

            query.Append(@"
                AND EXISTS
                (
                    SELECT 1

                    FROM gallery_face_matches fm

                    INNER JOIN gallery_people gp
                        ON fm.person_id = gp.person_id

                    WHERE fm.photo_id = p.photo_id
                    AND gp.is_active = 1
            ");

            string personName = txtPerson.Text.Trim();
            string designation = txtDesignation.Text.Trim();

            // PERSON NAME FILTER

            if (!string.IsNullOrEmpty(personName))
            {
                query.Append(
                    " AND gp.person_name LIKE @person ");

                cmd.Parameters.AddWithValue(
                    "@person", "%" + personName + "%");
            }

            // DESIGNATION FILTER

            if (!string.IsNullOrEmpty(designation))
            {
                query.Append(
                    " AND gp.designation LIKE @designation ");

                cmd.Parameters.AddWithValue(
                    "@designation", "%" + designation + "%");
            }

            query.Append(" ) ");

            query.Append(@"
                ORDER BY
                    e.event_year DESC,
                    e.event_name,
                    p.photo_name

                LIMIT 1000
            ");

            cmd.CommandText = query.ToString();

            using (MySqlDataAdapter adapter =
                new MySqlDataAdapter(cmd))
            {
                adapter.Fill(dt);
            }
        }

        PrepareResultData(dt);

        rptPersonPhotos.DataSource = dt;
        rptPersonPhotos.DataBind();

        pnlPersonPhotos.Visible = dt.Rows.Count > 0;

        if (dt.Rows.Count == 0)
        {
            lblMessage.Text =
                "No matching photos found. Check the person details " +
                "or confirm that face matching has been completed.";
        }
        else
        {
            lblMessage.Text =
                dt.Rows.Count +
                " matching photo(s) found.";
        }
    }

    // PREPARE PHOTO URL, MONTH NAME AND GALLERY URL

    private void PrepareResultData(DataTable dt)
    {
        if (!dt.Columns.Contains("PhotoUrl"))
        {
            dt.Columns.Add("PhotoUrl", typeof(string));
        }

        if (!dt.Columns.Contains("MonthName"))
        {
            dt.Columns.Add("MonthName", typeof(string));
        }

        if (!dt.Columns.Contains("GalleryUrl"))
        {
            dt.Columns.Add("GalleryUrl", typeof(string));
        }

        foreach (DataRow row in dt.Rows)
        {
            // PHOTO URL

            row["PhotoUrl"] =
                GetPhotoUrl(row["photo_path"].ToString());

            // MONTH NAME

            if (row["event_month"] != DBNull.Value)
            {
                int month =
                    Convert.ToInt32(row["event_month"]);

                row["MonthName"] =
                    new DateTime(2000, month, 1)
                    .ToString("MMMM", CultureInfo.InvariantCulture);
            }
            else
            {
                row["MonthName"] = "Not available";
            }

            // EVENT GALLERY URL

            if (dt.Columns.Contains("event_id"))
            {
                string eventId = row["event_id"].ToString();

                row["GalleryUrl"] =
                    "Gallery.aspx?event_id=" +
                    HttpUtility.UrlEncode(eventId);
            }
        }
    }

    // CONVERT RELATIVE PHOTO PATH INTO BROWSER URL

    private string GetPhotoUrl(string relativePhotoPath)
    {
        if (String.IsNullOrWhiteSpace(relativePhotoPath))
        {
            return "";
        }

        return PhotoUrl.Build(relativePhotoPath.Trim());
    }





    // SEARCH BUTTON
    protected void btnSearch_Click(object sender, EventArgs e)
    {
        try
        {
            // Hide previous results before displaying new results
            pnlEvents.Visible = false;
            pnlPersonPhotos.Visible = false;

            lblMessage.CssClass = "message";

            string personName = txtPerson.Text.Trim();
            string designation = txtDesignation.Text.Trim();

            // If person name or designation is entered,
            // search photos using registered face matches.
            if (!String.IsNullOrEmpty(personName) ||
                !String.IsNullOrEmpty(designation))
            {
                SearchPersonPhotos();
            }
            else
            {
                // Otherwise search events using year,
                // event name and month filters.
                SearchEvents();
            }
        }
        catch (Exception ex)
        {
            ShowError(ex);
        }
    }

    // RESET BUTTON

    protected void btnReset_Click(object sender, EventArgs e)
    {
        ddlYear.SelectedValue = "0";
        ddlMonth.SelectedValue = "0";

        txtEvent.Text = "";
        txtPerson.Text = "";
        txtDesignation.Text = "";

        rptEvents.DataSource = null;
        rptEvents.DataBind();

        rptPersonPhotos.DataSource = null;
        rptPersonPhotos.DataBind();

        pnlEvents.Visible = false;
        pnlPersonPhotos.Visible = false;

        lblMessage.CssClass = "message";

        lblMessage.Text =
            "Filters cleared. Select your search filters.";
    }

    // DISPLAY ERRORS

    private void ShowError(Exception ex)
    {
        pnlEvents.Visible = false;
        pnlPersonPhotos.Visible = false;

        lblMessage.CssClass = "message error";

        lblMessage.Text =
            "Error: " + Server.HtmlEncode(ex.Message);
    }
}
