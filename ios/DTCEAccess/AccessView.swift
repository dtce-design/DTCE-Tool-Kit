import SwiftUI
import UniformTypeIdentifiers
import UIKit

struct AccessView: View {
    @StateObject private var model = AccessModel()
    @Environment(\.scenePhase) private var phase
    @Environment(\.colorScheme) private var appearance
    @Environment(\.colorSchemeContrast) private var contrast
    @State private var choosingFile = false
    @State private var confirmRemove = false
    private let navy = Color(red:0.08,green:0.13,blue:0.20)
    private var accent: Color { appearance == .dark ? Color(red:0.42,green:0.86,blue:0.87) : Color(red:0.00,green:0.37,blue:0.42) }
    private var primaryButton: Color { appearance == .dark ? Color(red:0.06,green:0.38,blue:0.43) : Color(red:0.03,green:0.28,blue:0.34) }
    private var outline: Color { Color.primary.opacity(contrast == .increased ? 0.45 : appearance == .dark ? 0.22 : 0.14) }
    private var inputSurface: Color { Color(uiColor:.tertiarySystemGroupedBackground) }
    /// Every workspace, grouped, with a sub check box each (owner, 19 December 2026); same list as Windows (src/ProgramAccess.cs Workspaces) and the web
    /// generator. (level, name, access); access 0 = a group heading (the rows under it). Rows with the same access check together.
    private static let workspaces: [(Int,String,Int)] = [
        (0,"Schedule Formatters",0),
        (1,"Beam Schedule Formatter",65),(1,"Slab Schedule Formatter",65),(1,"Column Schedule Formatter",65),(1,"Foundation Formatter",65),
        (0,"Bill of Quantities",0),
        (1,"Bill of Quantities / Estimators",2),(1,"Bar Bending Schedule",4096),
        (0,"Design Sheets",0),
        (1,"Design Loads",0),
        (2,"Live Loads",18560),(2,"Dead Loads",18560),(2,"Wind Load (NSCP 2015)",18560),(2,"Earthquake Load & RSA Curve Builder",18560),(2,"Load Combinations (NSCP 2015)",18560),
        (1,"Foundations",0),
        (2,"Strap Foundation",1024),(2,"Pile Capacity",1024),(2,"Pile Cap Design",1024),
        (1,"Trusses",0),
        (2,"Truss Connections",32),(2,"Truss Support on RC",512),
        (1,"Beam Design (with deflection)",256),(1,"Purlin Design",16),(1,"Splice, Development & Hooks",4),(1,"Staircase Design",8192),
        (0,"STAAD and Structural Report",0),
        (1,"STAAD (Beam Offsets, Floor Diaphragm)",256),(1,"Structural Report (RCDC / SFA)",256)]
    private func maskOf(_ i: Int) -> Int { let w = Self.workspaces[i]; if w.2 != 0 { return w.2 }; var m = 0, j = i + 1; while j < Self.workspaces.count && Self.workspaces[j].0 > w.0 { m |= Self.workspaces[j].2; j += 1 }; return m }
    private var selectedMask: Int { model.allowedApps.reduce(0) { $0 | $1 } }
    private func workspaceRow(_ i: Int) -> some View {
        let w = Self.workspaces[i], m = maskOf(i), s = selectedMask
        let all = (s & m) == m, some = (s & m) != 0
        let font: Font = w.2 != 0 ? .subheadline : w.0 == 0 ? .subheadline.bold() : .subheadline.weight(.semibold)
        return Button { toggle(i); model.touch() } label: {
            HStack(spacing:10) {
                Image(systemName:all ? "checkmark.circle.fill" : some ? "minus.circle.fill" : "circle").font(.title3).foregroundStyle(some ? accent : Color.secondary)
                Text(w.1).font(font).foregroundStyle(.primary).multilineTextAlignment(.leading)
                Spacer(minLength:0)
            }.padding(.leading,CGFloat(w.0) * 24).padding(.top,w.0 == 0 && i > 0 ? 10 : 0).contentShape(Rectangle())
        }.buttonStyle(.plain).accessibilityAddTraits(all ? AccessibilityTraits.isSelected : AccessibilityTraits())
    }
    private func toggle(_ i: Int) { let m = maskOf(i), s = selectedMask; model.allowedApps = AccessModel.bits((s & m) == m ? s & ~m : s | m) }
    private let timer = Timer.publish(every:1,on:.main,in:.common).autoconnect()
    var body: some View {
        ZStack {
            NavigationStack {
                ScrollView {
                    VStack(alignment:.leading,spacing:20) {
                        HStack(spacing:14) {
                            Image("DTCELogo").resizable().scaledToFit().frame(width:56,height:56).padding(6).background(Color.white).clipShape(RoundedRectangle(cornerRadius:14)).overlay(RoundedRectangle(cornerRadius:14).strokeBorder(outline,lineWidth:1))
                            VStack(alignment:.leading) { Text(model.isDemo ? "REVIEW DEMO":"OWNER TOOLS").font(.caption2.bold()).tracking(2); Text("Access Admin").font(.title2.bold()); Text("DTCE Tool Kit").foregroundStyle(.secondary).font(.subheadline) }
                            Spacer()
                            Image(systemName:model.isDemo ? "testtube.2":model.unlocked ? "lock.open.fill":"faceid").font(.title2).foregroundStyle(model.unlocked ? Color.green:accent).accessibilityLabel(model.isDemo ? "Demo mode":model.unlocked ? "Unlocked":"Locked")
                        }
                        card {
                            if model.isDemo {
                                Label("DEMO MODE",systemImage:"testtube.2").font(.headline).accessibilityIdentifier("demo-banner")
                                Text("Sample approvals only. These codes cannot activate Windows. Your saved administrator key is not used or replaced.").font(.footnote)
                                Button("Exit demo mode") { model.lock() }.buttonStyle(.bordered).accessibilityIdentifier("exit-demo")
                            } else {
                            HStack { Text("1. Signing key").font(.headline); Spacer(); if model.unlocked { Button("Lock") { model.lock() } } }
                            if model.hasSavedKey {
                                Label("Saved in this iPhone Keychain",systemImage:"checkmark.shield").font(.subheadline).foregroundStyle(.secondary)
                                if !model.unlocked { Button { Task { await model.unlockKey() } } label: { Label("Unlock with Face ID",systemImage:"faceid").frame(maxWidth:.infinity) }.buttonStyle(.borderedProminent).tint(primaryButton).foregroundStyle(.white).disabled(model.busy) }
                            }
                            DisclosureGroup(model.hasSavedKey ? "Import / replace signing key":"Import your mobile key") {
                                VStack(alignment:.leading,spacing:12) {
                                    Text("Use the password-protected .dtcekey exported by Windows Admin. The Windows DAT cannot be imported directly.").font(.footnote).foregroundStyle(.secondary)
                                    Button("Choose mobile key from Files") { choosingFile = true }.buttonStyle(.bordered).disabled(model.busy)
                                    Text(model.fileName).font(.caption).foregroundStyle(.secondary)
                                    SecureField("Export password",text:$model.password).textContentType(.password).textInputAutocapitalization(.never).autocorrectionDisabled().textFieldStyle(.roundedBorder)
                                    Button("Import & protect with Face ID") { Task { await model.importKey() } }.buttonStyle(.borderedProminent).tint(primaryButton).foregroundStyle(.white).disabled(model.busy || model.password.isEmpty)
                                }.padding(.top,10)
                            }
                            if model.busy { ProgressView("Processing securely on this iPhone…").font(.caption) }
                            Text("Locks when backgrounded and after 5 minutes of inactivity. Face ID enrollment changes require importing the key again.").font(.caption).foregroundStyle(.secondary)
                            Button("Try demo mode") { model.startDemo() }.buttonStyle(.bordered).disabled(model.busy).accessibilityIdentifier("start-demo")
                            Text("Preview sample approvals without importing a key. Demo codes cannot activate Windows.").font(.caption).foregroundStyle(.secondary)
                            }
                        }
                        card {
                            Text("2. Access type & permissions").font(.headline)
                            Picker("Code type",selection:$model.certification) {
                                Text("Normal access").tag(false)
                                Text("Certification").tag(true)
                            }.pickerStyle(.segmented).accessibilityIdentifier("code-type")
                            if model.certification {
                                TextField("Exact User app version",text:$model.userVersion).textInputAutocapitalization(.never).autocorrectionDisabled().textFieldStyle(.roundedBorder).accessibilityLabel("Exact User app version")
                                Text(model.isDemo ? "Demo of a 30-day version-specific certification code. Sample output cannot activate Windows.":"30 days. No request needed. All apps included. Anyone holding this code can use the matching version until expiry. Share only in Notes for certification.").font(.footnote).foregroundStyle(.secondary)
                            } else {
                            ZStack(alignment:.topLeading) {
                                TextEditor(text:$model.request).font(.system(.footnote,design:.monospaced)).foregroundStyle(.primary).scrollContentBackground(.hidden).frame(minHeight:100).padding(8).textInputAutocapitalization(.characters).autocorrectionDisabled().accessibilityLabel("User request code")
                                if model.request.isEmpty { Text("Paste the DTCE request code here").font(.footnote.monospaced()).foregroundStyle(.secondary).padding(.horizontal,13).padding(.top,16).allowsHitTesting(false) }
                            }.background(inputSurface,in:RoundedRectangle(cornerRadius:10)).overlay(RoundedRectangle(cornerRadius:10).strokeBorder(outline,lineWidth:1))
                            Text("Paste the complete request (DTCE-...) from the User app.").font(.caption).foregroundStyle(.secondary)
                            Text("Allow these workspaces").font(.subheadline.weight(.semibold))
                            ForEach(0..<Self.workspaces.count,id:\.self) { i in workspaceRow(i) }
                            Text("Workspaces with the same access are checked together.").font(.caption).foregroundStyle(.secondary)
                            Label("Project Information included",systemImage:"checkmark.circle.fill").foregroundStyle(accent).font(.caption)
                            }
                            Button(model.isDemo ? (model.certification ? "Generate demo certification":"Generate demo access") : model.certification ? "Generate certification code":"Generate 8-hour access") { model.generate() }.buttonStyle(.borderedProminent).tint(primaryButton).foregroundStyle(.white).frame(maxWidth:.infinity).disabled(!model.unlocked || model.busy || (!model.certification && model.allowedApps.isEmpty)).accessibilityIdentifier("generate-code")
                            Text(model.isDemo ? "Sample timing only; demo codes cannot activate Windows." : model.certification ? "Requires updated User v1.4.27 or newer, matching the version above. Thirty days starts at generation." : "Eight hours starts at generation. Keep iPhone Date & Time set automatically.").font(.caption).foregroundStyle(.secondary)
                        }
                        card {
                            Text(model.isDemo ? "3. Demo output":"3. Send access code").font(.headline)
                            if model.code.isEmpty { Text("Your code will appear here.").font(.footnote).foregroundStyle(.secondary) }
                            else {
                                Text(model.code).accessibilityIdentifier("generated-code").font(.system(.caption,design:.monospaced)).foregroundStyle(.primary).textSelection(.enabled).fixedSize(horizontal:false,vertical:true).frame(maxWidth:.infinity,alignment:.leading).padding(12).background(inputSurface,in:RoundedRectangle(cornerRadius:10)).overlay(RoundedRectangle(cornerRadius:10).strokeBorder(outline,lineWidth:1))
                                if let expiry = model.expires { Text("Expires \(expiry.formatted(date:.abbreviated,time:.shortened))").font(.caption).foregroundStyle(.secondary) }
                                HStack { Button { UIPasteboard.general.string = model.code; model.message = model.isDemo ? "Demo code copied; it cannot activate Windows.":"Access code copied."; model.touch() } label: { Label("Copy",systemImage:"doc.on.doc") }.buttonStyle(.bordered)
                                    ShareLink(item:model.code) { Label("Share",systemImage:"square.and.arrow.up") }.buttonStyle(.bordered)
                                }
                            }
                        }
                        Text(model.message).font(.footnote).foregroundStyle(.primary).frame(maxWidth:.infinity,alignment:.leading).padding(14).background(Color(uiColor:.secondarySystemGroupedBackground),in:RoundedRectangle(cornerRadius:12)).overlay(RoundedRectangle(cornerRadius:12).strokeBorder(outline,lineWidth:1)).accessibilityAddTraits(.updatesFrequently)
                        VStack(alignment:.leading,spacing:8) {
                            if !model.isDemo { Text("Key ID: \(model.keyId)").font(.caption.monospaced()) }
                            Text("No signing server. Key import and access generation work on this device.").font(.caption).foregroundStyle(.secondary)
                            if model.hasSavedKey && !model.isDemo { Button("Remove saved signing key",role:.destructive) { confirmRemove = true }.font(.footnote) }
                        }.padding(.horizontal,4)
                    }.padding(20)
                }.background(Color(.systemGroupedBackground)).navigationTitle(model.isDemo ? "DTCE Demo":"DTCE Access").navigationBarTitleDisplayMode(.inline)
            }.tint(accent)
            if phase != .active { navy.ignoresSafeArea().overlay { VStack(spacing:14) { Image(systemName:"faceid").font(.system(size:46)); Text("DTCE Access Admin").font(.headline) }.foregroundStyle(.white) } }
        }
        .fileImporter(isPresented:$choosingFile,allowedContentTypes:[.item],allowsMultipleSelection:false) { result in
            switch result { case .success(let urls): if let url=urls.first { model.select(url) }; case .failure(let error): model.message=error.localizedDescription }
        }
        .confirmationDialog("Remove the key from this iPhone? Keep the original encrypted export so you can import it again.",isPresented:$confirmRemove,titleVisibility:.visible) { Button("Remove saved key",role:.destructive) { model.forget() } }
        .onChange(of:phase) { value in if value == .background { model.lock() } }
        .onReceive(timer) { _ in model.checkTimeout() }
        .simultaneousGesture(TapGesture().onEnded { model.touch() })
    }
    private func card<Content:View>(@ViewBuilder content:()->Content)->some View {
        VStack(alignment:.leading,spacing:14,content:content).frame(maxWidth:.infinity,alignment:.leading).padding(20).foregroundStyle(.primary).background(Color(uiColor:.secondarySystemGroupedBackground),in:RoundedRectangle(cornerRadius:18)).overlay(RoundedRectangle(cornerRadius:18).strokeBorder(outline,lineWidth:1))
    }
}

#if DEBUG
struct AccessView_Previews: PreviewProvider {
    static var previews: some View {
        Group {
            AccessView().preferredColorScheme(.light).previewDisplayName("Light appearance")
            AccessView().preferredColorScheme(.dark).previewDisplayName("Dark appearance")
        }
    }
}
#endif

