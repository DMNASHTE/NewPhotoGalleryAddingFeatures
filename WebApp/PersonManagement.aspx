
<%@ Page Language="C#" AutoEventWireup="true" CodeFile="PersonManagement.aspx.cs" Inherits="PersonManagementPage" %>

<!DOCTYPE html>
<html>
<head runat="server">
    <title>Person Management - Smart Photo Gallery</title>

    <meta name="viewport" content="width=device-width, initial-scale=1" />

    <style>
        * {
            box-sizing: border-box;
        }

        body {
            font-family: Arial, sans-serif;
            background: #f3f5fa;
            color: #172b4d;
            margin: 0;
            padding: 25px;
        }

        .wrap {
            max-width: 1150px;
            margin: auto;
        }

        .card {
            background: #ffffff;
            padding: 25px;
            margin-bottom: 22px;
            border-radius: 12px;
            box-shadow: 0 3px 12px rgba(0,0,0,0.05);
        }

        h2 {
            margin-top: 0;
            margin-bottom: 20px;
        }

        input[type=text],
        input[type=file] {
            width: 100%;
            padding: 11px;
            margin: 8px 0 15px;
            border: 1px solid #ccd3df;
            border-radius: 6px;
        }

        button,
        .btn {
            background: #405cf5;
            color: white;
            border: 0;
            border-radius: 7px;
            padding: 12px 18px;
            cursor: pointer;
            margin-top: 12px;
        }

        button:hover,
        .btn:hover {
            background: #2946d8;
        }

        .grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 15px;
        }

        .msg {
            display: block;
            margin: 12px 0;
            color: #b22;
        }

        .success {
            color: #16803c;
        }

        .info {
            color: #555;
            font-size: 13px;
        }

        .consent {
            display: block;
            margin: 12px 0;
        }

        table {
            width: 100%;
            border-collapse: collapse;
        }

        td, th {
            padding: 12px;
            border-bottom: 1px solid #ddd;
            text-align: left;
        }

        .photo-result {
            display: inline-block;
            width: 230px;
            vertical-align: top;
            margin: 10px;
            padding: 10px;
            background: #f8f9fc;
            border-radius: 8px;
        }

        .photo-result img {
            width: 100%;
            height: 150px;
            object-fit: cover;
            border-radius: 6px;
        }

        @media(max-width:650px) {
            body {
                padding: 10px;
            }

            .grid {
                grid-template-columns: 1fr;
            }

            .card {
                padding: 16px;
            }

            table {
                font-size: 12px;
            }

            td, th {
                padding: 7px;
            }
        }
    </style>
</head>

<body>

<form id="form1" runat="server">

    <div class="wrap">

        <!-- REGISTER PERSON -->
        <div class="card">

            <h2>Register New Person</h2>

            <div class="grid">

                <div>
                    <label>Person Name *</label>

                    <asp:TextBox
                        ID="txtName"
                        runat="server"
                        MaxLength="150"
                        placeholder="Enter person name" />
                </div>

                <div>
                    <label>Designation *</label>

                    <asp:TextBox
                        ID="txtDesignation"
                        runat="server"
                        MaxLength="150"
                        placeholder="Enter designation" />
                </div>

            </div>

            <label>Reference Photograph *</label>

            <asp:FileUpload
                ID="fuPhoto"
                runat="server" />

            <p class="info">
                Supported formats: JPG, JPEG and PNG.
                File size: 10 KB to 5 MB.
                Upload one clear photograph containing one face.
            </p>

            <asp:CheckBox
                ID="chkConsent"
                runat="server"
                CssClass="consent"
                Text="I have permission to register and process this person's photograph." />

            <asp:Label
                ID="lblMessage"
                runat="server"
                CssClass="msg" />

            <asp:Button
                ID="btnRegister"
                runat="server"
                Text="Register Person"
                CssClass="btn"
                OnClick="btnRegister_Click" />

        </div>


        <!-- ARCHIVE PROCESSING -->
        <div class="card">

            <h2>Archive Processing</h2>

            
            <p>
    Scan archive photographs and find registered people
    using the Python AI face recognition service.
</p>

            <asp:Button
                ID="btnProcess"
                runat="server"
                Text="Scan / Match Archive"
                CssClass="btn"
                OnClick="btnProcess_Click" />

            <asp:Label
                ID="lblProcess"
                runat="server"
                CssClass="msg" />

        </div>


        <!-- REGISTERED PEOPLE -->
        <div class="card">

            <h2>Registered People</h2>

            <asp:Label
                ID="lblPeople"
                runat="server"
                CssClass="msg" />

            <asp:GridView
                ID="gvPeople"
                runat="server"
                AutoGenerateColumns="false"
                DataKeyNames="PersonId"
                OnRowDeleting="gvPeople_RowDeleting"
                EmptyDataText="No registered people found."
                Width="100%">

                <Columns>

                    <asp:BoundField
                        DataField="PersonId"
                        HeaderText="ID" />

                    <asp:BoundField
                        DataField="PersonName"
                        HeaderText="Name" />

                    <asp:BoundField
                        DataField="Designation"
                        HeaderText="Designation" />

                    <asp:BoundField
                        DataField="CreatedAt"
                        HeaderText="Registered"
                        DataFormatString="{0:dd-MM-yyyy HH:mm}" />

                    <asp:BoundField
                        DataField="MatchedPhotos"
                        HeaderText="Matched Photos" />

                    <asp:CommandField
                        ShowDeleteButton="true"
                        DeleteText="Deactivate" />

                </Columns>

            </asp:GridView>

        </div>


        <!-- SEARCH MATCHING PHOTOS -->
        <div class="card">

            <h2>Search Matching Photographs</h2>

            <asp:TextBox
                ID="txtSearch"
                runat="server"
                placeholder="Enter person name or keyword" />

            <asp:Button
                ID="btnSearch"
                runat="server"
                Text="Search"
                CssClass="btn"
                OnClick="btnSearch_Click" />

            <asp:Label
                ID="lblSearch"
                runat="server"
                CssClass="msg" />

            <asp:Repeater
                ID="rptResults"
                runat="server">

                <ItemTemplate>

                    <div class="photo-result">

                        <img
                            src='<%# ResolveUrl(SmartPhotoGallery.PhotoUrl.Build(Convert.ToString(Eval("RelativePath")))) %>'
                            alt="Matching photograph" />

                        <p>
                            <%#: Eval("PersonName") %>
                            —
                            <%#: Eval("Designation") %>
                        </p>

                        <p>
                            <%#: Eval("YearName") %>
                            /
                            <%#: Eval("EventName") %>
                        </p>

                        <p>
                            Similarity:
                            <%#: String.Format("{0:P1}", Eval("Similarity")) %>
                        </p>

                    </div>

                </ItemTemplate>

            </asp:Repeater>

        </div>

    </div>

</form>

</body>
</html>
