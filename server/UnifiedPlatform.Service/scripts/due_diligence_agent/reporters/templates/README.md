# Word Document Templates

This directory contains Word document templates for report generation.

## cover_template.docx (Cover Page)

The cover template is a Word document with placeholder text that gets replaced with actual project data. This allows you to design a professional cover page in Word and have it automatically filled with project information.

### Supported Placeholders

Use these placeholders in your template (they will be replaced with actual values):

| Placeholder | Description | Metadata Key |
|-------------|-------------|--------------|
| `{{PROJECT_NAME}}` | Project name | `project_name` |
| `{{PROJECT_NUMBER}}` | Project number | `project_no` |
| `{{COMPANY_NAME}}` | Company name | `company_name` |
| `{{PREPARED_BY}}` | Prepared by / Drawn by | `drawn_by` |
| `{{DATE}}` | Report date (auto-filled if not provided) | `date` |
| `{{COUNTY}}` | County name | `county` |
| `{{STATE}}` | State name | `state` |

### Creating a Cover Template

1. Open Microsoft Word and create a new document
2. Design your cover page layout with company branding
3. Insert placeholder text (e.g., `{{PROJECT_NAME}}`) where you want data to appear
4. Save as `cover_template.docx` in this directory
5. The report generator will automatically use it

### Generating a Default Template

To generate a starting template that you can customize:

```python
from due_diligence_agent.reporters.cover_template import create_default_cover_template
create_default_cover_template()
```

Or from the command line:
```bash
python -c "from due_diligence_agent.reporters.cover_template import create_default_cover_template; create_default_cover_template()"
```

### Tips

- Keep formatting simple - complex formatting may not survive the placeholder replacement
- Test with a sample report after making changes
- A cover page break is optional; the generator will insert one if missing
- For full cover fidelity (headers/footers, images), ensure `docxcompose` is installed
- You can include images/logos directly in the template

---

## atwell_template.docx (Document Styles)

To enable Atwell-branded Word documents, create a template file named `atwell_template.docx` in this directory.

### How to Create the Template

1. Open Microsoft Word and create a new blank document
2. Configure the following settings:

#### Page Setup
- **Margins**: 1" top/bottom, 1.25" left, 1" right
- **Page size**: Letter (8.5" x 11")
- **Orientation**: Portrait

#### Define Custom Styles

Open the Styles pane (Ctrl+Alt+Shift+S) and modify these styles:

| Style Name | Font | Size | Color | Formatting |
|------------|------|------|-------|------------|
| Heading 1 | Arial | 16pt | Navy (#003366) | Bold |
| Heading 2 | Arial | 14pt | Navy (#003366) | Bold |
| Heading 3 | Arial | 12pt | Navy (#003366) | Bold |
| Normal | Arial | 11pt | Black | Regular |
| List Bullet | Arial | 11pt | Black | 0.25" indent |
| List Number | Arial | 11pt | Black | 0.25" indent |
| Quote | Arial | 10pt | Gray (#666666) | Italic, 0.5" indent |

#### Table Style (Optional)

Create a custom table style named "Atwell Table":
- Header row: Bold, Navy background, white text
- Body rows: Alternating light gray/white
- Borders: 0.5pt gray

#### Header/Footer (Optional)

- **Header**: Atwell logo (left), project name placeholder (right)
- **Footer**: Page number centered

### Saving the Template

1. Save the file as `atwell_template.docx` in this directory
2. The report generator will automatically use it for all Word output

### Without a Template

If no template file exists, the report generator will create documents using Word's default styles. The output will be functional but won't have Atwell branding.

### Testing

After creating the template, test it by running:

```bash
python -m due_diligence_agent.orchestrator test_aoi.shp -o output --generate-report
```

Check `output/report.docx` to verify the branding is applied correctly.
