
using System;
using System.IO;
using System.Web.UI;
using System.Web.UI.WebControls;
using SmartPhotoGallery;

public partial class PersonManagementPage : Page
{
    protected void Page_Load(object sender, EventArgs e)
    {
        if (!IsPostBack)
        {
            BindPeople();
        }
    }

    // REGISTER PERSON
    protected void btnRegister_Click(object sender, EventArgs e)
    {
        lblMessage.Text = "";
        lblMessage.CssClass = "msg";

        string name = txtName.Text.Trim();
        string designation = txtDesignation.Text.Trim();

        string[] allowedExtensions =
        {
            ".jpg",
            ".jpeg",
            ".png"
        };

        if (String.IsNullOrWhiteSpace(name))
        {
            ShowMessage("Please enter person name.");
            return;
        }

        if (String.IsNullOrWhiteSpace(designation))
        {
            ShowMessage("Please enter designation.");
            return;
        }

        if (!chkConsent.Checked)
        {
            ShowMessage("Please confirm permission to register this photograph.");
            return;
        }

        if (!fuPhoto.HasFile)
        {
            ShowMessage("Please select a reference photograph.");
            return;
        }

        string extension =
            Path.GetExtension(fuPhoto.FileName).ToLowerInvariant();

        if (Array.IndexOf(allowedExtensions, extension) < 0)
        {
            ShowMessage("Only JPG, JPEG and PNG photographs are supported.");
            return;
        }

        int fileSize = fuPhoto.PostedFile.ContentLength;

        if (fileSize < 10 * 1024)
        {
            ShowMessage("Photograph must be at least 10 KB.");
            return;
        }

        if (fileSize > 5 * 1024 * 1024)
        {
            ShowMessage("Photograph must not exceed 5 MB.");
            return;
        }

        string tempPath = Path.Combine(
            Path.GetTempPath(),
            Guid.NewGuid().ToString("N") + extension
        );

        try
        {
            fuPhoto.SaveAs(tempPath);

            int personId = PersonService.Register(
                name,
                designation,
                tempPath
            );

            lblMessage.Text =
                "Person registered successfully. Person ID: " + personId;

            lblMessage.CssClass = "msg success";

            txtName.Text = "";
            txtDesignation.Text = "";
            chkConsent.Checked = false;

            BindPeople();
        }
        catch (Exception ex)
        {
            lblMessage.Text =
                "Registration failed: " +
                Server.HtmlEncode(ex.Message);

            lblMessage.CssClass = "msg";
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                try
                {
                    File.Delete(tempPath);
                }
                catch
                {
                    // Temporary-file cleanup can be retried later.
                }
            }
        }
    }


    // SCAN / INDEX / MATCH ARCHIVE

    protected void btnProcess_Click(object sender, EventArgs e)
    {
        lblProcess.Text = "";
        lblProcess.CssClass = "msg";

        btnProcess.Enabled = false;

        try
        {
            // Step 1: Scan archive folders and update MySQL.
            ArchiveScanner.Sync();

            // Step 2: Ask Python to detect faces and match
            // registered people against archive photographs.
            MatchSummary match =
                FaceMatchingService.RebuildMatches();

            lblProcess.Text =
                "Archive processing completed successfully. " +
                "Total photos: " + match.TotalPhotos +
                "; Processed: " + match.PhotosProcessed +
                "; Failed: " + match.PhotosFailed +
                "; Matches found: " + match.Matches +
                "; Registered templates: " +
                match.RegisteredTemplates +
                "; Similarity threshold: " +
                match.SimilarityThreshold;

            lblProcess.CssClass = "msg success";

            BindPeople();
        }
        catch (Exception ex)
        {
            lblProcess.Text =
                "Processing failed: " +
                Server.HtmlEncode(ex.Message);

            lblProcess.CssClass = "msg";
        }
        finally
        {
            btnProcess.Enabled = true;
        }
    }


    // SEARCH MATCHING PHOTOGRAPHS
    protected void btnSearch_Click(object sender, EventArgs e)
    {
        lblSearch.Text = "";

        try
        {
            rptResults.DataSource =
                PhotoSearchService.Search(txtSearch.Text.Trim());

            rptResults.DataBind();

            if (rptResults.Items.Count == 0)
            {
                lblSearch.Text = "No matching photographs found.";
            }
        }
        catch (Exception ex)
        {
            lblSearch.Text =
                "Search failed: " +
                Server.HtmlEncode(ex.Message);
        }
    }


    // DEACTIVATE PERSON
    protected void gvPeople_RowDeleting(
        object sender,
        GridViewDeleteEventArgs e)
    {
        try
        {
            int personId =
                Convert.ToInt32(gvPeople.DataKeys[e.RowIndex].Value);

            PersonService.Delete(personId);

            lblPeople.Text =
                "Person deactivated successfully.";

            lblPeople.CssClass = "msg success";

            BindPeople();
        }
        catch (Exception ex)
        {
            lblPeople.Text =
                "Unable to deactivate person: " +
                Server.HtmlEncode(ex.Message);
        }

        e.Cancel = true;
    }


    // LOAD REGISTERED PEOPLE
    private void BindPeople()
    {
        gvPeople.DataSource = PersonService.GetAll();
        gvPeople.DataBind();
    }


    // DISPLAY VALIDATION MESSAGE
    private void ShowMessage(string message)
    {
        lblMessage.Text = Server.HtmlEncode(message);
        lblMessage.CssClass = "msg";
    }
}
