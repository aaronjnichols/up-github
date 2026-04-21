import { routes } from './app.routes';

describe('app routes', () => {
  it('should use the corporate sustainability dashboard as the canonical ESG route', () => {
    const route = routes.find((x) => x.path === 'corporate-sustainability-dashboard');

    expect(route).toBeTruthy();
    expect(route?.loadChildren).toBeTypeOf('function');
  });

  it('should redirect the old ESG dashboard home route to the new canonical route', () => {
    const route = routes.find((x) => x.path === 'esg-dashboard');

    expect(route).toMatchObject({
      path: 'esg-dashboard',
      pathMatch: 'full',
      redirectTo: 'corporate-sustainability-dashboard',
    });
  });

  it('should redirect the old ESG dashboard admin route to the new canonical admin route', () => {
    const route = routes.find((x) => x.path === 'esg-dashboard/admin');

    expect(route).toMatchObject({
      path: 'esg-dashboard/admin',
      pathMatch: 'full',
      redirectTo: 'corporate-sustainability-dashboard/admin',
    });
  });
});
