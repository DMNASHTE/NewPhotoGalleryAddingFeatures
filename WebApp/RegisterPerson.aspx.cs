
using System;
using System.IO;
using System.Net;
using System.Text;
using System.Collections.Generic;
using System.Web;
using System.Web.UI;
using System.Web.Script.Serialization;
using System.Configuration;

public partial class RegisterPerson : System.Web.UI.Page
{
    private const int MaxImageSize = 5 * 1024 * 1024;

    protected override void OnInit(EventArgs e)
    {
        base.OnInit(e);

        this.UnobtrusiveValidationMode =
            System.Web.UI.UnobtrusiveValidationMode.None;
    }

    protected void Page_Load(object sender, EventArgs e)
    {
    }

    protected void btnRegister_Click(object sender, EventArgs e)
    {
        lblMessage.Text = "";

        string personName = txtPersonName.Text.Trim();
        string designation = txtDesignation.Text.Trim();

        // Validate person name
        if (String.IsNullOrWhiteSpace(personName))
        {
            ShowMessage("Please enter person name.", true);
            return;
        }

        if (personName.Length > 200)
        {
            ShowMessage("Person name cannot exceed 200 characters.", true);
            return;
        }

        // Validate designation
        if (designation.Length > 150)
        {
            ShowMessage("Designation cannot exceed 150 characters.", true);
            return;
        }

        // Validate consent
        if (!chkConsent.Checked)
        {
            ShowMessage("Please confirm permission to register this person.", true);
            return;
        }

        // Validate uploaded image
        if (!fuPersonImage.HasFile)
        {
            ShowMessage("Please select one photograph.", true);
            return;
        }

        HttpPostedFile image = fuPersonImage.PostedFile;

        if (image == null || image.ContentLength <= 0)
        {
            ShowMessage("Selected photograph is empty.", true);
            return;
        }

        if (image.ContentLength > MaxImageSize)
        {
            ShowMessage("Image must not exceed 5 MB.", true);
            return;
        }

        string extension =
            Path.GetExtension(image.FileName).ToLowerInvariant();

        if (extension != ".jpg" &&
            extension != ".jpeg" &&
            extension != ".png")
        {
            ShowMessage("Only JPG, JPEG and PNG images are allowed.", true);
            return;
        }

        try
        {
            // Read Python AI service URL
            string apiUrl =
                ConfigurationManager.AppSettings["AIServiceUrl"];

            if (String.IsNullOrWhiteSpace(apiUrl))
            {
                ShowMessage(
                    "AIServiceUrl is missing from Web.config.",
                    true
                );
                return;
            }

            apiUrl = apiUrl.Trim().TrimEnd('/');

            string registrationUrl =
                apiUrl + "/register-person";

            // Send photograph and person details to Python
            string response = SendRegistrationRequest(
                registrationUrl,
                personName,
                designation,
                image,
                extension
            );

            // Read JSON response
            JavaScriptSerializer serializer =
                new JavaScriptSerializer();

            Dictionary<string, object> result =
                serializer.Deserialize<Dictionary<string, object>>(
                    response
                );

            if (result == null || !result.ContainsKey("success"))
            {
                ShowMessage(
                    "Python service returned an unexpected response: " +
                    Shorten(response),
                    true
                );
                return;
            }

            bool success =
                Convert.ToBoolean(result["success"]);

            string message =
                result.ContainsKey("message")
                ? Convert.ToString(result["message"])
                : "No message returned by Python service.";

            if (success)
            {
                string personId =
                    result.ContainsKey("person_id")
                    ? Convert.ToString(result["person_id"])
                    : "Not returned";

                ShowMessage(
                    "Person registered successfully. " +
                    message + " Person ID: " + personId,
                    false
                );

                txtPersonName.Text = "";
                txtDesignation.Text = "";
                chkConsent.Checked = false;
            }
            else
            {
                ShowMessage(
                    "Registration failed: " + message,
                    true
                );
            }
        }
        catch (WebException ex)
        {
            string error = GetWebExceptionDetails(ex);

            ShowMessage(
                "Python service communication failed: " + error,
                true
            );
        }
        catch (Exception ex)
        {
            ShowMessage(
                "Registration failed: " + ex.Message,
                true
            );
        }
    }

    private string SendRegistrationRequest(
        string url,
        string personName,
        string designation,
        HttpPostedFile image,
        string extension)
    {
        string boundary =
            "---------------------------" +
            Guid.NewGuid().ToString("N");

        HttpWebRequest request =
            (HttpWebRequest)WebRequest.Create(url);

        request.Method = "POST";

        request.ContentType =
            "multipart/form-data; boundary=" + boundary;

        request.Timeout = 120000;
        request.ReadWriteTimeout = 120000;
        request.KeepAlive = false;
        request.AllowWriteStreamBuffering = true;

        request.Accept = "application/json";

        using (MemoryStream body = new MemoryStream())
        {
            // Person name
            WriteFormField(
                body, boundary, "person_name", personName
            );

            // Designation
            WriteFormField(
                body, boundary, "designation", designation
            );

            // Consent
            WriteFormField(
                body, boundary, "consent", "true"
            );

            // Image content type
            string contentType =
                extension == ".png"
                ? "image/png"
                : "image/jpeg";

            // File header
            string fileHeader =
                "--" + boundary + "\r\n" +
                "Content-Disposition: form-data; " +
                "name=\"photo\"; filename=\"person" +
                extension + "\"\r\n" +
                "Content-Type: " + contentType + "\r\n\r\n";

            byte[] headerBytes =
                Encoding.ASCII.GetBytes(fileHeader);

            body.Write(
                headerBytes, 0, headerBytes.Length
            );

            // Copy uploaded photograph
            image.InputStream.Position = 0;

            image.InputStream.CopyTo(body);

            // New line after file
            byte[] newLine =
                Encoding.ASCII.GetBytes("\r\n");

            body.Write(newLine, 0, newLine.Length);

            // End multipart request
            string ending =
                "--" + boundary + "--\r\n";

            byte[] endingBytes =
                Encoding.ASCII.GetBytes(ending);

            body.Write(
                endingBytes, 0, endingBytes.Length
            );

            request.ContentLength = body.Length;

            body.Position = 0;

            using (Stream requestStream =
                request.GetRequestStream())
            {
                body.CopyTo(requestStream);
            }
        }

        // Read Python response
        using (HttpWebResponse response =
            (HttpWebResponse)request.GetResponse())
        {
            using (Stream responseStream =
                response.GetResponseStream())
            {
                using (StreamReader reader =
                    new StreamReader(responseStream))
                {
                    return reader.ReadToEnd();
                }
            }
        }
    }

    private void WriteFormField(
        MemoryStream body,
        string boundary,
        string fieldName,
        string value)
    {
        string field =
            "--" + boundary + "\r\n" +
            "Content-Disposition: form-data; name=\"" +
            fieldName + "\"\r\n" +
            "Content-Type: text/plain; charset=utf-8\r\n\r\n" +
            value + "\r\n";

        byte[] bytes =
            Encoding.UTF8.GetBytes(field);

        body.Write(bytes, 0, bytes.Length);
    }

    private string GetWebExceptionDetails(WebException ex)
    {
        HttpWebResponse response =
            ex.Response as HttpWebResponse;

        if (response == null)
        {
            return ex.Message;
        }

        string responseBody = "";

        using (Stream responseStream =
            response.GetResponseStream())
        {
            if (responseStream != null)
            {
                using (StreamReader reader =
                    new StreamReader(responseStream))
                {
                    responseBody = reader.ReadToEnd();
                }
            }
        }

        return "HTTP " +
            ((int)response.StatusCode).ToString() +
            " " + response.StatusDescription +
            ". Response: " + Shorten(responseBody);
    }

    private string Shorten(string value)
    {
        if (String.IsNullOrEmpty(value))
            return "";

        value = value.Replace("\r", " ")
                     .Replace("\n", " ");

        if (value.Length > 700)
            value = value.Substring(0, 700) + "...";

        return value;
    }

    private void ShowMessage(string message, bool isError)
    {
        lblMessage.Text = Server.HtmlEncode(message);

        lblMessage.ForeColor = isError
            ? System.Drawing.Color.Red
            : System.Drawing.Color.Green;
    }
}
