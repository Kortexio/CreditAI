# Manual Data Entry Screens - CreditAI

## Date: 2026-06-04

## Overview

This document describes the **10 specific manual data entry screens** created for CreditAI, each dedicated to a specific data source with optimized forms, contextual validations, filling guides, and checklists.

---

## 📋 Created Screens (Total: 10)

### 1. **CRC/CIRBE** - Central Credit Register
**Route:** `/requests/{requestId}/manual-data/crc`  
**File:** `src/CreditAI.Web/Pages/ManualData/CrcEntry.razor`

**Purpose:**  
Manual entry of credit data from the Central Credit Register (Portugal - BdP) or CIRBE (Spain - Bank of Spain).

**Fields:**
- ✅ Has active incidents? (boolean) *required*
- ✅ Number of active contracts (number) *required*
- ✅ Justification (text) *required*

**Features:**
- ℹ️ Informative card about CRC vs CIRBE
- 📋 Verification checklist
- 🔗 Direct links to BdP and Bank of Spain portals
- ⚠️ Contextual alerts for active incidents

---

### 2. **World-Check** - AML Sanctions
**Route:** `/requests/{requestId}/manual-data/worldcheck`  
**File:** `src/CreditAI.Web/Pages/ManualData/WorldCheckEntry.razor`

**Purpose:**  
AML/PEP sanctions screening required by law (EU Directive 2015/849).

**Fields:**
- ✅ Match on sanctions lists? (boolean) *required*
- ✅ Politically Exposed Person (PEP)? (boolean) *required*
- ✅ Justification and evidence (text) *required*

**Features:**
- 🚨 CRITICAL alert for matches (requires investigation)
- 📋 Complete AML checklist
- 🔗 Links to OFAC, UN, EU lists
- ⚠️ Enhanced Due Diligence workflow for PEPs

---

### 3. **Citius** - Portugal Judicial Data
**Route:** `/requests/{requestId}/manual-data/citius`  
**File:** `src/CreditAI.Web/Pages/ManualData/CitiusEntry.razor`

**Purpose:**  
Manual query to Citius portal (Portuguese judicial data) - **NO API available**.

**Fields:**
- ✅ Active insolvency proceedings (number) *required*
- ✅ Active enforcement proceedings (number) *required*
- ❌ Total debt amount EUR (number) *optional*
- ❌ Criminal records (boolean) *optional*
- ✅ Justification and source (text) *required*

**Features:**
- ⚖️ Interpretation guide (0 proceedings = ✅, 3+ = 🚨)
- 📋 Query checklist
- 🔗 Direct link to Citius portal
- ⚠️ GDPR warning about criminal records query

---

### 4. **Yapily** - Open Banking
**Route:** `/requests/{requestId}/manual-data/yapily`  
**File:** `src/CreditAI.Web/Pages/ManualData/YapilyEntry.razor`

**Purpose:**  
Manual entry of banking data (PSD2 Open Banking) when Yapily API fails.

**Fields:**
- ✅ Monthly net income EUR (number) *required*
- ✅ Income stability index 0-1 (number) *required*
- ❌ 90-day average balance EUR (number) *optional*
- ✅ Justification and data source (text) *required*

**Features:**
- 🏦 Open Banking (PSD2) explanation
- ✅ Stability index calculation guide (1.0 = fixed, 0.5 = variable)
- 📋 Consent and statements checklist
- ⚠️ Explicit GDPR consent requirement

---

### 5. **Moody's EDF** - Probability of Default
**Route:** `/requests/{requestId}/manual-data/moodys`  
**File:** `src/CreditAI.Web/Pages/ManualData/MoodysEntry.razor`

**Purpose:**  
Expected Default Frequency (EDF™) - quantitative 1-year default probability.

**Fields:**
- ✅ Probability of Default - EDF™ 0-1 (number) *required*
- ✅ Loss Given Default - LGD 0-1 (number) *required*
- ✅ Justification and source (text) *required*

**Features:**
- 📊 Automatic Expected Loss calculation (EL = PD × LGD)
- 🎨 Visual risk indicators (🟢 <1%, 🔴 >10%)
- 💡 EDF interpretation guide (Aaa-C)
- 📋 Typical LGD by debt type (Senior Secured: 30-40%)

---

### 6. **ESG Ratings** - Sustainability
**Route:** `/requests/{requestId}/manual-data/esg`  
**File:** `src/CreditAI.Web/Pages/ManualData/EsgEntry.razor`

**Purpose:**  
Environmental, social and governance (ESG) ratings for non-financial risk assessment.

**Fields:**
- ✅ ESG risk score 0-1 (number) *required*
- ❌ Climate risk 0-1 (number) *optional*
- ✅ Justification and source (text) *required*

**Features:**
- 🌱 E/S/G pillars explanation
- 📊 Score interpretation (0-0.10 = Negligible, >0.40 = Severe)
- ⚠️ High ESG risk sectors list
- 🔗 Links to Sustainalytics, MSCI, S&P Global

---

### 7. **SABI** - Iberian Financial Analysis
**Route:** `/requests/{requestId}/manual-data/sabi`  
**File:** `src/CreditAI.Web/Pages/ManualData/SabiEntry.razor`

**Purpose:**  
Financial ratios of Iberian companies (Bureau van Dijk).

**Fields:**
- ✅ Net Worth Ratio (number) *required*
- ✅ Current Ratio (number) *required*
- ✅ Justification and source (text) *required*

**Features:**
- 📐 Ratio formulas (Equity/Total Assets, CA/CL)
- 🎨 Automatic interpretation (🟢 >50%, 🔴 <15%)
- 📊 Liquidity guide (Current Ratio ≥2.0 = good)
- 📋 Financial statements checklist

---

### 8. **Orbis** - Global Financial Data
**Route:** `/requests/{requestId}/manual-data/orbis`  
**File:** `src/CreditAI.Web/Pages/ManualData/OrbisEntry.razor`

**Purpose:**  
Global financial data from +400M companies (Bureau van Dijk).

**Fields:**
- ✅ Turnover (Millions EUR) *required*
- ✅ EBITDA Margin 0-1 (number) *required*
- ✅ Justification and source (text) *required*

**Features:**
- 💡 EBITDA explanation
- 📊 Typical EBITDA margins by sector (Technology: 20-40%, Supermarkets: 2-5%)
- 🎨 Automatic margin interpretation (🟢 ≥30%, 🔴 negative)
- 🔢 EBITDA calculation formula

---

### 9. **IES** - Simplified Business Information
**Route:** `/requests/{requestId}/manual-data/ies`  
**File:** `src/CreditAI.Web/Pages/ManualData/IesEntry.razor`

**Purpose:**  
Sector-normalized revenue growth index (Portugal - AT/INE/BPSTAT).

**Fields:**
- ✅ IES Revenue Index (number) *required*
- ✅ Justification and calculation (text) *required*

**Features:**
- 🔢 CAGR calculation formula
- 📊 Index interpretation (1.0 = in line with sector, >1.2 = strong)
- 💡 Step-by-step index calculation
- 🔗 Links to Finance Portal, INE, BPstat

---

### 10. **Creditsafe** - Commercial Credit Rating
**Route:** `/requests/{requestId}/manual-data/creditsafe`  
**File:** `src/CreditAI.Web/Pages/ManualData/CreditsafeEntry.razor`

**Purpose:**  
Commercial credit rating and suggested credit limit (largest European provider).

**Fields:**
- ✅ Suggested Credit Limit (thousands EUR) *required*
- ✅ Justification and source (text) *required*

**Features:**
- ⭐ Rating Bands interpretation (A-E)
- 📊 Credit Score explanation (0-100)
- 💡 Guide for using limit in bank credit
- 🎨 Visual limit indicators (🟢 ≥€1M, 🔴 <€25k)

---

## 🎨 Features Common to All Screens

### 1. **Responsive Layout (2 columns)**
- **Left Column (8/12):** Main form
- **Right Column (4/12):** Sidebar with:
  - 📋 Verification checklist
  - 💡 Interpretation guides
  - 📊 References and benchmarks
  - 🔗 Useful links

### 2. **Real-time Validations**
- Required fields marked with `*`
- Range validation (e.g., 0-1 for percentages)
- Contextual error messages
- Submission blocked if invalid

### 3. **Visual Feedback**
- ✅ **Success alerts:** Green (data saved)
- ⚠️ **Warning alerts:** Yellow (special attention)
- 🚨 **Error alerts:** Red (blockers)
- 🎨 **Dynamic indicators:** Colors change based on values

### 4. **Contextual Help Text**
- Tooltips on fields
- Filling examples
- Detailed placeholders
- Explained formulas and calculations

### 5. **Navigation**
- "← Back" button to main page
- Automatic redirection after submission (2s)
- Links to related pages

### 6. **Audit**
- Mandatory justification field
- Automatic timestamp (backend)
- Analyst logging (backend)
- Reference to attached documents

---

## 🔄 Integration with Main Page

The main manual entry page (`ManualDataEntry.razor`) was updated to include:

### **Quick Access Card**
```
🎯 Specific Forms by Data Source
Use dedicated forms for better experience and contextual guides:

[🏦 CRC] [⚠️ World-Check] [💳 Yapily] [⚖️ Citius] ...
```

- Shows only forms for failed/pending sources
- Colored buttons with distinctive icons
- One click takes to specific form

### **Generic Form (Fallback)**
Maintained for compatibility with sources without specific screen or for quick filling of multiple sources.

---

## 📊 Source → Screen Mapping

| Data Source | Route | Icon | Color | Segments |
|-------------|-------|------|-------|----------|
| CRC/CIRBE | `/crc` | 🏦 | Blue | Consumer, SME, Corporate |
| World-Check | `/worldcheck` | ⚠️ | Red | All |
| Yapily | `/yapily` | 💳 | Green | Consumer, SME |
| Citius | `/citius` | ⚖️ | Gray | SME, Corporate |
| Moody's EDF | `/moodys` | 📊 | Black | SME, Corporate |
| ESG Ratings | `/esg` | 🌱 | Green | SME, Corporate |
| SABI | `/sabi` | 📈 | Blue | SME, Corporate |
| Orbis | `/orbis` | 🌍 | Cyan | SME, Corporate |
| IES | `/ies` | 📋 | Gray | SME, Corporate |
| Creditsafe | `/creditsafe` | ⭐ | Yellow | SME, Corporate |

---

## ✅ Implementation Checklist

- ✅ 10 specific screens created
- ✅ Validations implemented
- ✅ Contextual help text
- ✅ Verification checklists
- ✅ Useful links to external sources
- ✅ Visual value interpretation
- ✅ Backend API integration
- ✅ Screen navigation
- ✅ Post-submission redirection
- ✅ Quick access card on main page
- ✅ No linter errors
- ✅ Responsive layout (desktop/tablet)

---

## 🚀 Future Improvements (Optional)

1. **Document Upload per Screen:**
   - Integrate OCR button in each specific screen
   - Pre-select data source automatically

2. **History by Source:**
   - Show last manual entries for that source
   - Compare current values with historical

3. **Cross Validations:**
   - Alerts if values are inconsistent between sources
   - E.g., very high EDF but Creditsafe with high limit

4. **Justification Templates:**
   - Buttons to insert pre-defined templates
   - E.g., "Portal unavailable - client data"

5. **Calculated Fields:**
   - Auto-calculate ratios if user enters absolute values
   - E.g., enter Equity and Total Assets → calculates Net Worth Ratio

---

## 📝 User Documentation

### **For Analysts:**

**How to use specific screens:**

1. Access pending credit request
2. Click "Manual data"
3. If there are pending sources, you'll see colored buttons at the top
4. Click the button for the source you want to fill
5. Fill the form following instructions and checklist
6. Add detailed justification
7. Submit data
8. System redirects back automatically

**Tip:** Use specific forms whenever possible - they have guides, examples, and more rigorous validations!

---

## 🔧 Technical Notes

### **Architecture:**
- Each screen is an independent Blazor Server page
- Reuses `CreditAiApiClient` for submission
- Follows same audit flow as generic manual entry
- Client-side + server-side validations

### **Files:**
```
src/CreditAI.Web/Pages/ManualData/
├── CrcEntry.razor           (CRC/CIRBE)
├── WorldCheckEntry.razor    (World-Check AML)
├── CitiusEntry.razor        (Citius)
├── YapilyEntry.razor        (Open Banking)
├── MoodysEntry.razor        (Moody's EDF)
├── EsgEntry.razor           (ESG Ratings)
├── SabiEntry.razor          (SABI)
├── OrbisEntry.razor         (Orbis)
├── IesEntry.razor           (IES)
└── CreditsafeEntry.razor    (Creditsafe)
```

### **API Endpoint Used:**
All screens submit to:
```
POST /api/manual-data/{requestId}
{
  "sourceKey": "...",
  "fields": { ... },
  "justification": "...",
  "submittedBy": "analyst@..."
}
```

---

## 📈 Impact

### **Before:**
- ❌ Single generic form
- ❌ No contextual guides
- ❌ Basic validations
- ❌ No checklists
- ❌ Confusing fields for analysts

### **After:**
- ✅ 10 dedicated specific screens
- ✅ Contextual guides on each screen
- ✅ Rigorous specific validations
- ✅ Verification checklists
- ✅ Detailed help text and examples
- ✅ Visual value interpretation
- ✅ Direct links to external sources
- ✅ Optimized UX by data type

**Result:** Reduction of manual entry errors, faster filling speed, and auditable compliance.
