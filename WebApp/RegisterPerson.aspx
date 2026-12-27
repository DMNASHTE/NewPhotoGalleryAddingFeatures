
<%@ Page Language="C#" AutoEventWireup="true" CodeFile="RegisterPerson.aspx.cs" Inherits="RegisterPerson" %>

<!DOCTYPE html>
<html>
<head runat="server">
    <title>Register Person - Photo Gallery</title>

    <meta name="viewport" content="width=device-width, initial-scale=1" />

    <link href="https://cdn.jsdelivr.net/npm/bootstrap@3.4.1/dist/css/bootstrap.min.css"
          rel="stylesheet" />

    <style>
        body {
            background: #f4f6f9;
            font-family: Arial, sans-serif;
        }

        .register-container {
            max-width: 550px;
            margin: 50px auto;
            background: #ffffff;
            padding: 30px;
            border-radius: 8px;
            box-shadow: 0 2px 12px rgba(0,0,0,0.08);
        }

        .register-title {
            color: #263238;
            margin-bottom: 25px;
            font-weight: bold;
        }

        .form-group label {
            font-weight: 600;
            margin-bottom: 8px;
        }

        .form-control {
            height: 42px;
        }

        .help-text {
            color: #777;
            font-size: 12px;
            margin-top: 7px;
        }

        .btn-register {
            background: #1976d2;
            color: white;
            border: none;
            padding: 11px 25px;
            border-radius: 4px;
        }

        .btn-register:hover {
            background: #125ca5;
            color: white;
        }

        .message {
            display: block;
            margin-top: 18px;
            font-weight: 600;
        }
    </style>
</head>

<body>

<form id="form1" runat="server" enctype="multipart/form-data">

    <div class="container">

        <div class="register-container">

            <h2 class="register-title">
                <span class="glyphicon glyphicon-user"></span>
                Register Person
            </h2>

            <!-- Person Name -->
            <div class="form-group">

                <label>Person Name</label>

                <asp:TextBox ID="txtPersonName"
                    runat="server"
                    CssClass="form-control"
                    MaxLength="200"
                    placeholder="Enter person's full name">
                </asp:TextBox>

                <asp:RequiredFieldValidator
                    ID="rfvPersonName"
                    runat="server"
                    ControlToValidate="txtPersonName"
                    ErrorMessage="Please enter person name."
                    ForeColor="Red"
                    Display="Dynamic">
                </asp:RequiredFieldValidator>

            </div>

            <!-- Designation -->
            <div class="form-group">

                <label>Designation</label>

                <asp:TextBox ID="txtDesignation"
                    runat="server"
                    CssClass="form-control"
                    MaxLength="150"
                    placeholder="Enter designation">
                </asp:TextBox>

            </div>

            <!-- Person Image -->
            <div class="form-group">

                <label>Person Photograph</label>

                <asp:FileUpload ID="fuPersonImage"
                    runat="server"
                    CssClass="form-control" />

                <p class="help-text">
                    Select one clear face photograph.
                    Supported formats: JPG, JPEG and PNG.
                    Maximum size: 5 MB.
                </p>

            </div>

            <!-- Consent -->
            <div class="checkbox">

                <label>
                    <asp:CheckBox ID="chkConsent" runat="server" />

                    I confirm that I have permission to register
                    and process this person's face data.
                </label>

            </div>

            <!-- Register Button -->
            <asp:Button ID="btnRegister"
                runat="server"
                Text="Register Person"
                CssClass="btn btn-register"
                OnClick="btnRegister_Click" />

            <!-- Message -->
            <asp:Label ID="lblMessage"
                runat="server"
                CssClass="message">
            </asp:Label>

        </div>

    </div>

</form>

</body>
</html>
