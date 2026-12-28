
<%@ Page Language="C#" AutoEventWireup="true" CodeFile="Default.aspx.cs" Inherits="Default" %>

<!DOCTYPE html>
<html>
<head runat="server">

    <title>Smart Photo Gallery Search</title>

    <meta name="viewport" content="width=device-width, initial-scale=1" />

    <style>

        * {
            box-sizing: border-box;
        }

        body {
            font-family: Arial, sans-serif;
            background: #f4f6f9;
            margin: 0;
            padding: 20px;
        }

        .container {
            max-width: 1250px;
            margin: auto;
        }

        /* SEARCH BOX */

        .search-box {
            background: #fff;
            padding: 22px;
            border-radius: 8px;
            box-shadow: 0 2px 8px rgba(0,0,0,0.08);
            margin-bottom: 20px;
        }

        .search-title {
            font-size: 24px;
            color: #243447;
            margin: 0 0 20px;
        }

        /* FILTER GRID */

        .filter-grid {
            display: grid;
            grid-template-columns: repeat(auto-fit, minmax(210px, 1fr));
            gap: 15px;
        }

        .filter-item label {
            display: block;
            font-weight: bold;
            margin-bottom: 7px;
            color: #333;
        }

        .filter-item input,
        .filter-item select {
            width: 100%;
            height: 42px;
            padding: 8px 10px;
            border: 1px solid #ccc;
            border-radius: 5px;
            background: #fff;
            font-size: 14px;
        }

        .filter-item input:focus,
        .filter-item select:focus {
            outline: none;
            border-color: #1769aa;
            box-shadow: 0 0 3px rgba(23,105,170,0.3);
        }

        /* BUTTONS */

        .buttons {
            margin-top: 20px;
        }

        .btn {
            padding: 11px 24px;
            border: 0;
            border-radius: 5px;
            cursor: pointer;
            color: white;
            font-size: 14px;
            margin-right: 8px;
        }

        .btn-search {
            background: #1769aa;
        }

        .btn-search:hover {
            background: #0d5188;
        }

        .btn-reset {
            background: #666;
        }

        .btn-reset:hover {
            background: #444;
        }

        /* MESSAGE */

        .message {
            display: block;
            margin: 15px 0;
            color: #333;
            font-size: 14px;
        }

        .error {
            color: #c62828;
            font-weight: bold;
        }

        /* RESULT SECTION */

        .section-title {
            color: #243447;
            font-size: 21px;
            margin: 25px 0 15px;
        }

        .result-grid {
            display: grid;
            grid-template-columns: repeat(auto-fill, minmax(230px, 1fr));
            gap: 18px;
        }

        /* RESULT CARD */

        .result-card {
            background: #fff;
            border-radius: 8px;
            overflow: hidden;
            box-shadow: 0 2px 7px rgba(0,0,0,0.10);
            color: inherit;
            text-decoration: none;
            display: block;
            transition: box-shadow 0.2s;
        }

        .result-card:hover {
            box-shadow: 0 4px 12px rgba(0,0,0,0.18);
        }

        .result-card img {
            width: 100%;
            height: 190px;
            object-fit: cover;
            display: block;
            background: #eee;
        }

        .result-info {
            padding: 13px;
            overflow-wrap: anywhere;
        }

        .result-info strong {
            display: block;
            margin-bottom: 8px;
            color: #243447;
            font-size: 16px;
        }

        .result-info span {
            display: block;
            font-size: 13px;
            color: #555;
            margin-top: 6px;
        }

        .view-text {
            color: #1769aa !important;
            font-weight: bold;
            margin-top: 10px !important;
        }

        /* MOBILE */

        @media (max-width: 600px) {

            body {
                padding: 10px;
            }

            .search-box {
                padding: 15px;
            }

            .search-title {
                font-size: 21px;
            }

            .result-grid {
                grid-template-columns: repeat(auto-fill, minmax(160px, 1fr));
                gap: 12px;
            }

            .result-card img {
                height: 150px;
            }

            .btn {
                margin-bottom: 8px;
            }
        }

    </style>

</head>

<body>

    <form id="form1" runat="server">

        <div class="container">

            <!-- SEARCH FILTERS -->

            <div class="search-box">

                <h2 class="search-title">
                    Smart Photo Gallery Search
                </h2>

                <div class="filter-grid">

                    <!-- YEAR -->

                    <div class="filter-item">

                        <label for="ddlYear">Year</label>

                        <asp:DropDownList
                            ID="ddlYear"
                            runat="server">
                        </asp:DropDownList>

                    </div>

                    <!-- EVENT NAME -->

                    <div class="filter-item">

                        <label for="txtEvent">Event Name</label>

                        <asp:TextBox
                            ID="txtEvent"
                            runat="server"
                            placeholder="Enter event name">
                        </asp:TextBox>

                    </div>

                    <!-- MONTH -->

                    <div class="filter-item">

                        <label for="ddlMonth">Month</label>

                        <asp:DropDownList
                            ID="ddlMonth"
                            runat="server">
                        </asp:DropDownList>

                    </div>

                    <!-- PERSON NAME -->

                    <div class="filter-item">

                        <label for="txtPerson">Person Name</label>

                        <asp:TextBox
                            ID="txtPerson"
                            runat="server"
                            placeholder="Enter person name">
                        </asp:TextBox>

                    </div>

                    <!-- DESIGNATION -->

                    <div class="filter-item">

                        <label for="txtDesignation">Designation</label>

                        <asp:TextBox
                            ID="txtDesignation"
                            runat="server"
                            placeholder="Enter designation">
                        </asp:TextBox>

                    </div>

                </div>

                <!-- SEARCH AND RESET -->
                



                
<!-- SEARCH AND RESET BUTTONS -->
<div class="buttons">

    <asp:Button
        ID="btnSearch"
        runat="server"
        Text="Search"
        CssClass="btn btn-search"
        OnClick="btnSearch_Click" />

    <asp:Button
        ID="btnReset"
        runat="server"
        Text="Reset"
        CssClass="btn btn-reset"
        CausesValidation="false"
        OnClick="btnReset_Click" />

</div>

            </div>

            <!-- SEARCH MESSAGE -->

            <asp:Label
                ID="lblMessage"
                runat="server"
                CssClass="message">
            </asp:Label>

            <!-- EVENT SEARCH RESULTS -->

            <asp:Panel
                ID="pnlEvents"
                runat="server"
                Visible="false">

                <h3 class="section-title">
                    Events
                </h3>

                <div class="result-grid">

                    <asp:Repeater
                        ID="rptEvents"
                        runat="server">

                        <ItemTemplate>

                            <a class="result-card"
                               href='<%#: Eval("GalleryUrl") %>'>

                                <img
                                    src='<%#: Eval("PhotoUrl") %>'
                                    alt="Event photo"
                                    loading="lazy" />

                                <div class="result-info">

                                    <strong>
                                        <%#: Eval("event_name") %>
                                    </strong>

                                    <span>
                                        Year: <%#: Eval("event_year") %>
                                    </span>

                                    <span>
                                        Month: <%#: Eval("MonthName") %>
                                    </span>

                                    <span class="view-text">
                                        Click to view event photos
                                    </span>

                                </div>

                            </a>

                        </ItemTemplate>

                    </asp:Repeater>

                </div>

            </asp:Panel>

            <!-- PERSON SEARCH RESULTS -->

            <asp:Panel
                ID="pnlPersonPhotos"
                runat="server"
                Visible="false">

                <h3 class="section-title">
                    Person Matching Photos
                </h3>

                <div class="result-grid">

                    <asp:Repeater
                        ID="rptPersonPhotos"
                        runat="server">

                        <ItemTemplate>

                            <div class="result-card">

                                <img
                                    src='<%#: Eval("PhotoUrl") %>'
                                    alt="Person matching photo"
                                    loading="lazy" />

                                <div class="result-info">

                                    <strong>
                                        <%#: Eval("photo_name") %>
                                    </strong>

                                    <span>
                                        Event: <%#: Eval("event_name") %>
                                    </span>

                                    <span>
                                        Year: <%#: Eval("event_year") %>
                                    </span>

                                    <span>
                                        Month: <%#: Eval("MonthName") %>
                                    </span>

                                </div>

                            </div>

                        </ItemTemplate>

                    </asp:Repeater>

                </div>

            </asp:Panel>

        </div>

    </form>

</body>
</html>
